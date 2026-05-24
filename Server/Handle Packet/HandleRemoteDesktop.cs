using Server.Forms;
using Server.Helper;
using Server.MessagePack;
using Server.Connection;
using StreamLibrary;
using StreamLibrary.UnsafeCodecs;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Server.Handle_Packet
{
    public class HandleRemoteDesktop
    {
        public void Capture(Clients client, MsgPack unpack_msgpack)
        {
            try
            {
                string id = unpack_msgpack.ForcePathObject("ID").AsString;
                byte[] RdpStream = unpack_msgpack.ForcePathObject("Stream").GetAsBytes();
                if (RdpStream == null || RdpStream.Length == 0) return;
                int Screens = Convert.ToInt32(unpack_msgpack.ForcePathObject("Screens").GetAsInteger());

                // 使用 BeginInvoke 异步切到 UI 线程（不阻塞当前线程）
                Program.form1.BeginInvoke((MethodInvoker)(() =>
                {
                    try
                    {
                        FormRemoteDesktop RD = (FormRemoteDesktop)Application.OpenForms["RemoteDesktop:" + id];
                        if (RD == null)
                        {
                            client.Disconnected();
                            return;
                        }

                        if (RD.Client == null)
                        {
                            RD.Client = client;
                            RD.labelWait.Visible = false;
                            RD.timer1.Start();
                            RD.numericUpDown2.Maximum = Math.Max(0, Screens - 1);
                        }

                        using (MemoryStream stream = new MemoryStream(RdpStream))
                        {
                            var decoded = RD.decoder.DecodeData(stream);
                            if (decoded != null)
                            {
                                RD.GetImage = decoded;
                                RD.rdSize = decoded.Size;
                                RD.pictureBox1.Image = decoded;
                            }
                        }

                        RD.FPS++;
                        if (RD.sw.ElapsedMilliseconds >= 1000)
                        {
                            RD.Text = "RemoteDesktop:" + client.ID + "    FPS:" + RD.FPS + "    Screen:" + RD.rdSize.Width + " x " + RD.rdSize.Height + "    Size:" + Methods.BytesToString(RdpStream.Length);
                            RD.FPS = 0;
                            RD.sw = Stopwatch.StartNew();
                        }
                    }
                    catch { }
                }));
            }
            catch { }
        }
    }
}
