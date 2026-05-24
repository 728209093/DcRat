using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using StreamLibrary.src;

namespace StreamLibrary
{
    /// <summary>
    /// Media Foundation H.264 解码器封装。
    /// 用于服务端解码客户端发来的 H.264 视频流。
    /// </summary>
    public class MfH264Decoder : IDisposable
    {
        private IntPtr _transform;  // IMFTransform
        private int _width;
        private int _height;
        private bool _initialized;
        private bool _disposed;
        private Bitmap _decodedBitmap;
        private byte[] _tempBuffer;

        public bool IsInitialized { get { return _initialized; } }
        public int Width { get { return _width; } }
        public int Height { get { return _height; } }

        /// <summary>
        /// 初始化 H.264 解码器
        /// </summary>
        public bool Initialize(int width, int height)
        {
            try
            {
                _width = width;
                _height = height;

                int hr = MFStartup(MF_VERSION, 0);
                if (hr < 0) return false;

                // 创建 H.264 解码器 MFT
                Guid h264DecoderClsid = new Guid("62CE7E72-4C71-4d20-B15D-452831A87D9D"); // CLSID_CMSH264DecoderMFT
                hr = CoCreateInstance(ref h264DecoderClsid, IntPtr.Zero, 1,
                    ref IID_IMFTransform, out _transform);
                if (hr < 0) { MFShutdown(); return false; }

                // 设置输入类型 (H.264)
                IntPtr inputType;
                hr = MFCreateMediaType(out inputType);
                if (hr < 0) return false;

                try
                {
                    SetAttribute(inputType, MF_MT_MAJOR_TYPE, MFMediaType_Video);
                    SetAttribute(inputType, MF_MT_SUBTYPE, MFVideoFormat_H264);
                    SetAttributeSize(inputType, MF_MT_FRAME_SIZE, (uint)_width, (uint)_height);

                    hr = IMFTransform_SetInputType(_transform, 0, inputType, 0);
                    if (hr < 0) return false;
                }
                finally
                {
                    Marshal.Release(inputType);
                }

                // 设置输出类型 (RGB32)
                IntPtr outputType;
                hr = MFCreateMediaType(out outputType);
                if (hr < 0) return false;

                try
                {
                    SetAttribute(outputType, MF_MT_MAJOR_TYPE, MFMediaType_Video);
                    SetAttribute(outputType, MF_MT_SUBTYPE, MFVideoFormat_RGB32);
                    SetAttributeSize(outputType, MF_MT_FRAME_SIZE, (uint)_width, (uint)_height);

                    hr = IMFTransform_SetOutputType(_transform, 0, outputType, 0);
                    if (hr < 0) return false;
                }
                finally
                {
                    Marshal.Release(outputType);
                }

                hr = IMFTransform_ProcessMessage(_transform, MFT_MESSAGE_NOTIFY_BEGIN_STREAMING, IntPtr.Zero);
                if (hr < 0) return false;

                _decodedBitmap = new Bitmap(_width, _height, PixelFormat.Format32bppRgb);
                _tempBuffer = new byte[_width * _height * 4];
                _initialized = true;
                return true;
            }
            catch
            {
                Cleanup();
                return false;
            }
        }

        /// <summary>
        /// 解码 H.264 数据帧
        /// </summary>
        /// <param name="h264Data">H.264 编码数据</param>
        /// <param name="offset">偏移</param>
        /// <param name="length">长度</param>
        /// <returns>解码后的 Bitmap（内部复用，不要 Dispose）</returns>
        public Bitmap DecodeFrame(byte[] h264Data, int offset, int length)
        {
            if (!_initialized || _transform == IntPtr.Zero)
                return _decodedBitmap;

            try
            {
                // 创建输入 Sample
                IntPtr sample;
                int hr = MFCreateSample(out sample);
                if (hr < 0) return _decodedBitmap;

                try
                {
                    IntPtr buffer;
                    hr = MFCreateMemoryBuffer((uint)length, out buffer);
                    if (hr < 0) return _decodedBitmap;

                    try
                    {
                        IntPtr bufPtr;
                        uint maxLen, curLen;
                        hr = IMFMediaBuffer_Lock(buffer, out bufPtr, out maxLen, out curLen);
                        if (hr >= 0)
                        {
                            Marshal.Copy(h264Data, offset, bufPtr, length);
                            IMFMediaBuffer_Unlock(buffer);
                            IMFMediaBuffer_SetCurrentLength(buffer, (uint)length);
                        }

                        hr = IMFSample_AddBuffer(sample, buffer);
                    }
                    finally
                    {
                        Marshal.Release(buffer);
                    }

                    if (hr < 0) return _decodedBitmap;

                    // 送入解码器
                    hr = IMFTransform_ProcessInput(_transform, 0, sample, 0);
                }
                finally
                {
                    Marshal.Release(sample);
                }

                if (hr < 0) return _decodedBitmap;

                // 获取解码输出
                DrainOutput();
            }
            catch { }

            return _decodedBitmap;
        }

        private void DrainOutput()
        {
            while (true)
            {
                IntPtr outputSample;
                int hr = MFCreateSample(out outputSample);
                if (hr < 0) break;

                IntPtr outputBuffer;
                hr = MFCreateMemoryBuffer((uint)(_width * _height * 4), out outputBuffer);
                if (hr < 0) { Marshal.Release(outputSample); break; }

                hr = IMFSample_AddBuffer(outputSample, outputBuffer);
                Marshal.Release(outputBuffer);
                if (hr < 0) { Marshal.Release(outputSample); break; }

                MFT_OUTPUT_DATA_BUFFER outputData = new MFT_OUTPUT_DATA_BUFFER();
                outputData.pSample = outputSample;
                outputData.dwStreamID = 0;

                uint status;
                hr = IMFTransform_ProcessOutput(_transform, 0, 1, ref outputData, out status);

                if (hr == MF_E_TRANSFORM_NEED_MORE_INPUT)
                {
                    Marshal.Release(outputSample);
                    break;
                }

                if (hr < 0)
                {
                    Marshal.Release(outputSample);
                    break;
                }

                // 读取解码后的像素
                IntPtr outBuf;
                hr = IMFSample_GetBufferByIndex(outputData.pSample != IntPtr.Zero ? outputData.pSample : outputSample, 0, out outBuf);
                if (hr >= 0)
                {
                    IntPtr dataPtr;
                    uint maxLen, curLen;
                    hr = IMFMediaBuffer_Lock(outBuf, out dataPtr, out maxLen, out curLen);
                    if (hr >= 0 && curLen > 0)
                    {
                        // 拷贝到 Bitmap
                        BitmapData bd = _decodedBitmap.LockBits(
                            new Rectangle(0, 0, _width, _height),
                            ImageLockMode.WriteOnly,
                            PixelFormat.Format32bppRgb);

                        int copySize = Math.Min((int)curLen, bd.Stride * _height);
                        NativeMethods.memcpy(bd.Scan0, dataPtr, (uint)copySize);

                        _decodedBitmap.UnlockBits(bd);
                        IMFMediaBuffer_Unlock(outBuf);
                    }
                    Marshal.Release(outBuf);
                }

                if (outputData.pEvents != IntPtr.Zero)
                    Marshal.Release(outputData.pEvents);
                Marshal.Release(outputSample);
            }
        }

        private void Cleanup()
        {
            if (_transform != IntPtr.Zero)
            {
                try
                {
                    IMFTransform_ProcessMessage(_transform, MFT_MESSAGE_NOTIFY_END_OF_STREAM, IntPtr.Zero);
                }
                catch { }
                Marshal.Release(_transform);
                _transform = IntPtr.Zero;
            }
            _decodedBitmap?.Dispose();
            _decodedBitmap = null;
            MFShutdown();
            _initialized = false;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                Cleanup();
            }
        }

        #region Helper Methods

        private static void SetAttribute(IntPtr mediaType, Guid key, Guid value)
        {
            IMFAttributes_SetGUID(mediaType, ref key, ref value);
        }

        private static void SetAttributeSize(IntPtr mediaType, Guid key, uint width, uint height)
        {
            ulong packed = ((ulong)width << 32) | height;
            IMFAttributes_SetUINT64(mediaType, ref key, packed);
        }

        #endregion

        #region COM / P/Invoke

        private const uint MF_VERSION = 0x00020070;
        private const int MF_E_TRANSFORM_NEED_MORE_INPUT = unchecked((int)0xC00D6D72);
        private const uint MFT_MESSAGE_NOTIFY_BEGIN_STREAMING = 0x10000000;
        private const uint MFT_MESSAGE_NOTIFY_END_OF_STREAM = 0x10000002;

        private static readonly Guid MF_MT_MAJOR_TYPE = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        private static readonly Guid MF_MT_SUBTYPE = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        private static readonly Guid MF_MT_FRAME_SIZE = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
        private static readonly Guid MFMediaType_Video = new Guid("73646976-0000-0010-8000-00AA00389B71");
        private static readonly Guid MFVideoFormat_H264 = new Guid("34363248-0000-0010-8000-00AA00389B71");
        private static readonly Guid MFVideoFormat_RGB32 = new Guid("00000016-0000-0010-8000-00AA00389B71");
        private static Guid IID_IMFTransform = new Guid("bf94c121-5b05-4e6f-8000-ba598961414d");

        [StructLayout(LayoutKind.Sequential)]
        private struct MFT_OUTPUT_DATA_BUFFER
        {
            public uint dwStreamID;
            public IntPtr pSample;
            public uint dwStatus;
            public IntPtr pEvents;
        }

        [DllImport("mfplat.dll")] private static extern int MFStartup(uint version, uint flags);
        [DllImport("mfplat.dll")] private static extern int MFShutdown();
        [DllImport("mfplat.dll")] private static extern int MFCreateMediaType(out IntPtr mediaType);
        [DllImport("mfplat.dll")] private static extern int MFCreateSample(out IntPtr sample);
        [DllImport("mfplat.dll")] private static extern int MFCreateMemoryBuffer(uint maxLength, out IntPtr buffer);
        [DllImport("ole32.dll")] private static extern int CoCreateInstance(ref Guid clsid, IntPtr outer, uint context, ref Guid iid, out IntPtr instance);

        private static void IMFAttributes_SetGUID(IntPtr attrs, ref Guid key, ref Guid value)
        {
            IntPtr vtable = Marshal.ReadIntPtr(attrs);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 24 * IntPtr.Size);
            var func = (SetGUIDDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetGUIDDelegate));
            func(attrs, ref key, ref value);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetGUIDDelegate(IntPtr self, ref Guid key, ref Guid value);

        private static void IMFAttributes_SetUINT64(IntPtr attrs, ref Guid key, ulong value)
        {
            IntPtr vtable = Marshal.ReadIntPtr(attrs);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 22 * IntPtr.Size);
            var func = (SetUINT64Delegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetUINT64Delegate));
            func(attrs, ref key, value);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetUINT64Delegate(IntPtr self, ref Guid key, ulong value);

        private static int IMFTransform_SetOutputType(IntPtr transform, uint streamId, IntPtr type, uint flags)
        {
            IntPtr vtable = Marshal.ReadIntPtr(transform);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 22 * IntPtr.Size);
            var func = (SetTypeDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetTypeDelegate));
            return func(transform, streamId, type, flags);
        }

        private static int IMFTransform_SetInputType(IntPtr transform, uint streamId, IntPtr type, uint flags)
        {
            IntPtr vtable = Marshal.ReadIntPtr(transform);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 20 * IntPtr.Size);
            var func = (SetTypeDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetTypeDelegate));
            return func(transform, streamId, type, flags);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetTypeDelegate(IntPtr self, uint streamId, IntPtr type, uint flags);

        private static int IMFTransform_ProcessMessage(IntPtr transform, uint msg, IntPtr param)
        {
            IntPtr vtable = Marshal.ReadIntPtr(transform);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 25 * IntPtr.Size);
            var func = (ProcessMessageDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(ProcessMessageDelegate));
            return func(transform, msg, param);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ProcessMessageDelegate(IntPtr self, uint msg, IntPtr param);

        private static int IMFTransform_ProcessInput(IntPtr transform, uint streamId, IntPtr sample, uint flags)
        {
            IntPtr vtable = Marshal.ReadIntPtr(transform);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 26 * IntPtr.Size);
            var func = (ProcessInputDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(ProcessInputDelegate));
            return func(transform, streamId, sample, flags);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ProcessInputDelegate(IntPtr self, uint streamId, IntPtr sample, uint flags);

        private static int IMFTransform_ProcessOutput(IntPtr transform, uint flags, uint count,
            ref MFT_OUTPUT_DATA_BUFFER outputData, out uint status)
        {
            IntPtr vtable = Marshal.ReadIntPtr(transform);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 27 * IntPtr.Size);
            var func = (ProcessOutputDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(ProcessOutputDelegate));
            return func(transform, flags, count, ref outputData, out status);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ProcessOutputDelegate(IntPtr self, uint flags, uint count,
            ref MFT_OUTPUT_DATA_BUFFER outputData, out uint status);

        private static int IMFMediaBuffer_Lock(IntPtr buffer, out IntPtr ptr, out uint maxLen, out uint curLen)
        {
            IntPtr vtable = Marshal.ReadIntPtr(buffer);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 3 * IntPtr.Size);
            var func = (LockDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(LockDelegate));
            return func(buffer, out ptr, out maxLen, out curLen);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int LockDelegate(IntPtr self, out IntPtr ptr, out uint maxLen, out uint curLen);

        private static void IMFMediaBuffer_Unlock(IntPtr buffer)
        {
            IntPtr vtable = Marshal.ReadIntPtr(buffer);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 4 * IntPtr.Size);
            var func = (SimpleDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SimpleDelegate));
            func(buffer);
        }

        private static void IMFMediaBuffer_SetCurrentLength(IntPtr buffer, uint length)
        {
            IntPtr vtable = Marshal.ReadIntPtr(buffer);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 6 * IntPtr.Size);
            var func = (SetLengthDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetLengthDelegate));
            func(buffer, length);
        }

        private static int IMFSample_AddBuffer(IntPtr sample, IntPtr buffer)
        {
            IntPtr vtable = Marshal.ReadIntPtr(sample);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 42 * IntPtr.Size);
            var func = (AddBufferDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(AddBufferDelegate));
            return func(sample, buffer);
        }

        private static int IMFSample_GetBufferByIndex(IntPtr sample, uint index, out IntPtr buffer)
        {
            IntPtr vtable = Marshal.ReadIntPtr(sample);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 40 * IntPtr.Size);
            var func = (GetBufferByIndexDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(GetBufferByIndexDelegate));
            return func(sample, index, out buffer);
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SimpleDelegate(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetLengthDelegate(IntPtr self, uint length);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int AddBufferDelegate(IntPtr self, IntPtr buffer);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetBufferByIndexDelegate(IntPtr self, uint index, out IntPtr buffer);

        #endregion
    }
}
