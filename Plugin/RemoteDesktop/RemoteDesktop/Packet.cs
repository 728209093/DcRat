using MessagePackLib.MessagePack;
using Plugin.StreamLibrary;
using Plugin.StreamLibrary.src;
using Plugin.StreamLibrary.UnsafeCodecs;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Plugin
{
    public static class Packet
    {
        public static bool IsOk { get; set; }

        public static void Read(object data)
        {
            MsgPack unpack_msgpack = new MsgPack();
            unpack_msgpack.DecodeFromBytes((byte[])data);
            switch (unpack_msgpack.ForcePathObject("Pac_ket").AsString)
            {
                case "remoteDesktop":
                    {
                        switch (unpack_msgpack.ForcePathObject("Option").AsString)
                        {
                            case "capture":
                                {
                                    if (IsOk == true) return;
                                    IsOk = true;
                                    int quality = Convert.ToInt32(unpack_msgpack.ForcePathObject("Quality").AsInteger);
                                    int screen = Convert.ToInt32(unpack_msgpack.ForcePathObject("Screen").AsInteger);
                                    CaptureAndSend(quality, screen);
                                    break;
                                }

                            case "mouseClick":
                                {
                                    Point pos = new Point((Int32)unpack_msgpack.ForcePathObject("X").AsInteger, (Int32)unpack_msgpack.ForcePathObject("Y").AsInteger);
                                    Cursor.Position = pos;
                                    mouse_event((Int32)unpack_msgpack.ForcePathObject("Button").AsInteger, 0, 0, 0, 1);
                                    break;
                                }

                            case "mouseMove":
                                {
                                    Point position = new Point((Int32)unpack_msgpack.ForcePathObject("X").AsInteger, (Int32)unpack_msgpack.ForcePathObject("Y").AsInteger);
                                    Cursor.Position = position;
                                    break;
                                }

                            case "stop":
                                {
                                    IsOk = false;
                                    break;
                                }

                            case "keyboardClick":
                                {
                                    bool keyDown = Convert.ToBoolean(unpack_msgpack.ForcePathObject("keyIsDown").AsString);
                                    byte key = Convert.ToByte(unpack_msgpack.ForcePathObject("key").AsInteger);
                                    keybd_event(key, 0, keyDown ? (uint)0x0000 : (uint)0x0002, UIntPtr.Zero);
                                    break;
                                }
                        }
                        break;
                    }
            }
        }

        public static void CaptureAndSend(int quality, int Scrn)
        {
            Rectangle rect = Screen.AllScreens[Scrn].Bounds;
            Bitmap bmp = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb);
            Graphics graphics = Graphics.FromImage(bmp);
            BitmapData bmpData = null;
            IUnsafeCodec unsafeCodec = new UnsafeStreamCodec(quality);
            MemoryStream stream = new MemoryStream(512 * 1024);

            int frameCount = 0;
            const int KEYFRAME_INTERVAL = 60;
            const int TARGET_FRAME_TIME_MS = 33; // ~30fps 上限
            Stopwatch frameSw = new Stopwatch();

            while (IsOk && Connection.IsConnected)
            {
                frameSw.Restart();
                try
                {
                    // 定期强制全帧刷新
                    frameCount++;
                    if (frameCount >= KEYFRAME_INTERVAL)
                    {
                        frameCount = 0;
                        unsafeCodec = new UnsafeStreamCodec(quality);
                    }

                    // 抓屏（复用 Bitmap）
                    graphics.CopyFromScreen(rect.Left, rect.Top, 0, 0, rect.Size, CopyPixelOperation.SourceCopy);

                    // 绘制光标
                    CURSORINFO pci;
                    pci.cbSize = Marshal.SizeOf(typeof(CURSORINFO));
                    if (GetCursorInfo(out pci))
                    {
                        if (pci.flags == CURSOR_SHOWING)
                        {
                            DrawIcon(graphics.GetHdc(), pci.ptScreenPos.x - rect.Left, pci.ptScreenPos.y - rect.Top, pci.hCursor);
                            graphics.ReleaseHdc();
                        }
                    }

                    bmpData = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, bmp.PixelFormat);

                    stream.Position = 0;
                    stream.SetLength(0);

                    unsafeCodec.CodeImage(bmpData.Scan0, new Rectangle(0, 0, bmpData.Width, bmpData.Height), new Size(bmpData.Width, bmpData.Height), bmpData.PixelFormat, stream);

                    bmp.UnlockBits(bmpData);

                    if (stream.Length > 0)
                    {
                        byte[] streamBuf = stream.GetBuffer();
                        int streamLen = (int)stream.Length;

                        MsgPack msgpack = new MsgPack();
                        msgpack.ForcePathObject("Pac_ket").AsString = "remoteDesktop";
                        msgpack.ForcePathObject("ID").AsString = Connection.Hwid;

                        byte[] payload = new byte[streamLen];
                        System.Buffer.BlockCopy(streamBuf, 0, payload, 0, streamLen);
                        msgpack.ForcePathObject("Stream").SetAsBytes(payload);
                        msgpack.ForcePathObject("Screens").AsInteger = Screen.AllScreens.Length;
                        Connection.Send(msgpack.Encode2Bytes());
                    }

                    // 帧率限制 ~30fps
                    int elapsed = (int)frameSw.ElapsedMilliseconds;
                    if (elapsed < TARGET_FRAME_TIME_MS)
                    {
                        Thread.Sleep(TARGET_FRAME_TIME_MS - elapsed);
                    }
                }
                catch
                {
                    Connection.Disconnected();
                    break;
                }
            }

            IsOk = false;
            graphics?.Dispose();
            bmp?.Dispose();
            stream?.Dispose();
        }

        [DllImport("user32.dll")]
        static extern void mouse_event(int dwFlags, int dx, int dy, uint dwData, int dwExtraInfo);

        [DllImport("user32.dll")]
        internal static extern bool keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [StructLayout(LayoutKind.Sequential)]
        struct CURSORINFO
        {
            public Int32 cbSize;
            public Int32 flags;
            public IntPtr hCursor;
            public POINTAPI ptScreenPos;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct POINTAPI
        {
            public int x;
            public int y;
        }

        [DllImport("user32.dll")]
        static extern bool GetCursorInfo(out CURSORINFO pci);

        [DllImport("user32.dll")]
        static extern bool DrawIcon(IntPtr hDC, int X, int Y, IntPtr hIcon);
        const Int32 CURSOR_SHOWING = 0x00000001;
    }
}
