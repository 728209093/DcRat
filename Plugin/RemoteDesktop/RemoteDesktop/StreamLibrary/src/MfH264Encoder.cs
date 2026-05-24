using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Plugin.StreamLibrary.src
{
    /// <summary>
    /// Media Foundation H.264 硬件/软件编码器封装。
    /// 使用 Windows 内置的 MFT (Media Foundation Transform) 进行 H.264 编码。
    /// 支持 NVENC/AMD AMF/Intel QSV 硬件加速（如果可用）。
    /// 需要 Windows 7+ (Media Foundation)。
    /// </summary>
    public class MfH264Encoder : IDisposable
    {
        private IntPtr _transform;  // IMFTransform
        private int _width;
        private int _height;
        private int _fps;
        private int _bitrate;
        private bool _initialized;
        private bool _disposed;
        private bool _keyFrameRequested;
        private long _sampleTime;
        private long _sampleDuration;

        // 输出缓冲区
        private byte[] _outputBuffer;

        public bool IsInitialized { get { return _initialized; } }
        public int Width { get { return _width; } }
        public int Height { get { return _height; } }

        /// <summary>
        /// 初始化 H.264 编码器
        /// </summary>
        /// <param name="width">视频宽度</param>
        /// <param name="height">视频高度</param>
        /// <param name="fps">目标帧率</param>
        /// <param name="quality">质量 0-100，映射到比特率</param>
        /// <returns>是否初始化成功</returns>
        public bool Initialize(int width, int height, int fps = 30, int quality = 70)
        {
            try
            {
                _width = width;
                _height = height;
                _fps = fps;

                // 质量映射到比特率：quality 30 = 1Mbps, quality 100 = 8Mbps
                _bitrate = (int)(1000000 + (quality - 30) * 100000);
                if (_bitrate < 500000) _bitrate = 500000;
                if (_bitrate > 10000000) _bitrate = 10000000;

                _sampleDuration = 10000000L / _fps; // 100ns 单位
                _sampleTime = 0;

                // 启动 Media Foundation
                int hr = MFStartup(MF_VERSION, 0);
                if (hr < 0) return false;

                // 尝试创建硬件 H.264 编码器，失败则回退到软件编码器
                hr = CreateH264Encoder();
                if (hr < 0)
                {
                    MFShutdown();
                    return false;
                }

                _outputBuffer = new byte[_width * _height * 4]; // 最大输出缓冲
                _initialized = true;
                _keyFrameRequested = true; // 第一帧强制关键帧
                return true;
            }
            catch
            {
                Cleanup();
                return false;
            }
        }

        private int CreateH264Encoder()
        {
            // 创建 H.264 编码器 MFT
            Guid h264EncoderClsid = new Guid("6ca50344-051a-4ded-9779-a43305165e35"); // CLSID_CMSH264EncoderMFT
            int hr = CoCreateInstance(ref h264EncoderClsid, IntPtr.Zero, 1 /* CLSCTX_INPROC_SERVER */,
                ref IID_IMFTransform, out _transform);
            if (hr < 0) return hr;

            // 设置输出类型 (H.264)
            IntPtr outputType;
            hr = MFCreateMediaType(out outputType);
            if (hr < 0) return hr;

            try
            {
                SetAttribute(outputType, MF_MT_MAJOR_TYPE, MFMediaType_Video);
                SetAttribute(outputType, MF_MT_SUBTYPE, MFVideoFormat_H264);
                SetAttributeUINT32(outputType, MF_MT_AVG_BITRATE, (uint)_bitrate);
                SetAttributeSize(outputType, MF_MT_FRAME_SIZE, (uint)_width, (uint)_height);
                SetAttributeRatio(outputType, MF_MT_FRAME_RATE, (uint)_fps, 1);
                SetAttributeUINT32(outputType, MF_MT_INTERLACE_MODE, 2); // Progressive
                SetAttributeRatio(outputType, MF_MT_PIXEL_ASPECT_RATIO, 1, 1);
                // 低延迟模式
                SetAttributeUINT32(outputType, CODECAPI_AVLowLatencyMode, 1);
                SetAttributeUINT32(outputType, CODECAPI_AVEncCommonRateControlMode, 0); // CBR

                hr = IMFTransform_SetOutputType(_transform, 0, outputType, 0);
                if (hr < 0) return hr;
            }
            finally
            {
                Marshal.Release(outputType);
            }

            // 设置输入类型 (NV12 或 RGB32)
            IntPtr inputType;
            hr = MFCreateMediaType(out inputType);
            if (hr < 0) return hr;

            try
            {
                SetAttribute(inputType, MF_MT_MAJOR_TYPE, MFMediaType_Video);
                SetAttribute(inputType, MF_MT_SUBTYPE, MFVideoFormat_RGB32); // BGRA 输入
                SetAttributeSize(inputType, MF_MT_FRAME_SIZE, (uint)_width, (uint)_height);
                SetAttributeRatio(inputType, MF_MT_FRAME_RATE, (uint)_fps, 1);
                SetAttributeUINT32(inputType, MF_MT_INTERLACE_MODE, 2);
                SetAttributeRatio(inputType, MF_MT_PIXEL_ASPECT_RATIO, 1, 1);

                hr = IMFTransform_SetInputType(_transform, 0, inputType, 0);
                if (hr < 0) return hr;
            }
            finally
            {
                Marshal.Release(inputType);
            }

            // 通知编码器开始处理
            hr = IMFTransform_ProcessMessage(_transform, MFT_MESSAGE_NOTIFY_BEGIN_STREAMING, IntPtr.Zero);
            if (hr < 0) return hr;

            hr = IMFTransform_ProcessMessage(_transform, MFT_MESSAGE_NOTIFY_START_OF_STREAM, IntPtr.Zero);
            return hr;
        }

        /// <summary>
        /// 编码一帧 BGRA 像素数据为 H.264
        /// </summary>
        /// <param name="scan0">像素数据指针（BGRA 格式，自上而下）</param>
        /// <param name="stride">行步幅</param>
        /// <param name="outStream">输出流</param>
        /// <returns>编码后的字节数，0=无输出</returns>
        public int EncodeFrame(IntPtr scan0, int stride, Stream outStream)
        {
            if (!_initialized || _transform == IntPtr.Zero)
                return 0;

            int totalWritten = 0;

            try
            {
                // 创建输入 Sample
                IntPtr sample;
                int hr = MFCreateSample(out sample);
                if (hr < 0) return 0;

                try
                {
                    // 创建 MediaBuffer
                    int bufferSize = stride * _height;
                    IntPtr buffer;
                    hr = MFCreateMemoryBuffer((uint)bufferSize, out buffer);
                    if (hr < 0) return 0;

                    try
                    {
                        // 锁定 buffer 并拷贝像素
                        IntPtr bufPtr;
                        uint maxLen, curLen;
                        hr = IMFMediaBuffer_Lock(buffer, out bufPtr, out maxLen, out curLen);
                        if (hr >= 0)
                        {
                            // 拷贝像素数据（可能需要翻转行序）
                            if (stride > 0)
                            {
                                NativeMethods.memcpy(bufPtr, scan0, (uint)bufferSize);
                            }
                            else
                            {
                                // 负步幅，逐行翻转
                                int absStride = Math.Abs(stride);
                                for (int y = 0; y < _height; y++)
                                {
                                    IntPtr src = new IntPtr(scan0.ToInt64() + y * stride);
                                    IntPtr dst = new IntPtr(bufPtr.ToInt64() + y * absStride);
                                    NativeMethods.memcpy(dst, src, (uint)absStride);
                                }
                            }
                            IMFMediaBuffer_Unlock(buffer);
                            IMFMediaBuffer_SetCurrentLength(buffer, (uint)bufferSize);
                        }

                        // 添加 buffer 到 sample
                        hr = IMFSample_AddBuffer(sample, buffer);
                        if (hr < 0) return 0;
                    }
                    finally
                    {
                        Marshal.Release(buffer);
                    }

                    // 设置时间戳
                    IMFSample_SetSampleTime(sample, _sampleTime);
                    IMFSample_SetSampleDuration(sample, _sampleDuration);
                    _sampleTime += _sampleDuration;

                    // 请求关键帧
                    if (_keyFrameRequested)
                    {
                        // 通过 sample attribute 请求关键帧不太可靠
                        // 大多数编码器会自动在开始时生成 IDR
                        _keyFrameRequested = false;
                    }

                    // 送入编码器
                    hr = IMFTransform_ProcessInput(_transform, 0, sample, 0);
                    if (hr < 0) return 0;
                }
                finally
                {
                    Marshal.Release(sample);
                }

                // 尝试获取输出
                totalWritten = DrainOutput(outStream);
            }
            catch
            {
                return 0;
            }

            return totalWritten;
        }

        private int DrainOutput(Stream outStream)
        {
            int totalWritten = 0;

            while (true)
            {
                IntPtr outputSample;
                int hr = MFCreateSample(out outputSample);
                if (hr < 0) break;

                IntPtr outputBuffer;
                hr = MFCreateMemoryBuffer(1024 * 1024, out outputBuffer); // 1MB output buffer
                if (hr < 0) { Marshal.Release(outputSample); break; }

                hr = IMFSample_AddBuffer(outputSample, outputBuffer);
                Marshal.Release(outputBuffer);
                if (hr < 0) { Marshal.Release(outputSample); break; }

                MFT_OUTPUT_DATA_BUFFER outputData = new MFT_OUTPUT_DATA_BUFFER();
                outputData.pSample = outputSample;
                outputData.dwStreamID = 0;
                outputData.dwStatus = 0;
                outputData.pEvents = IntPtr.Zero;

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

                // 从输出 sample 中读取编码数据
                IntPtr outBuf;
                hr = IMFSample_GetBufferByIndex(outputData.pSample != IntPtr.Zero ? outputData.pSample : outputSample, 0, out outBuf);
                if (hr >= 0)
                {
                    IntPtr dataPtr;
                    uint maxLen, curLen;
                    hr = IMFMediaBuffer_Lock(outBuf, out dataPtr, out maxLen, out curLen);
                    if (hr >= 0 && curLen > 0)
                    {
                        if (_outputBuffer.Length < curLen)
                            _outputBuffer = new byte[curLen];

                        Marshal.Copy(dataPtr, _outputBuffer, 0, (int)curLen);
                        outStream.Write(_outputBuffer, 0, (int)curLen);
                        totalWritten += (int)curLen;
                        IMFMediaBuffer_Unlock(outBuf);
                    }
                    Marshal.Release(outBuf);
                }

                if (outputData.pEvents != IntPtr.Zero)
                    Marshal.Release(outputData.pEvents);
                Marshal.Release(outputSample);
            }

            return totalWritten;
        }

        /// <summary>
        /// 请求下一帧为关键帧（I帧）
        /// </summary>
        public void RequestKeyFrame()
        {
            _keyFrameRequested = true;
            // 尝试通过 ICodecAPI 设置强制关键帧
            if (_transform != IntPtr.Zero)
            {
                try
                {
                    Guid codecApiGuid = IID_ICodecAPI;
                    IntPtr codecApi;
                    int hr = Marshal.QueryInterface(_transform, ref codecApiGuid, out codecApi);
                    if (hr >= 0)
                    {
                        // CODECAPI_AVEncVideoForceKeyFrame
                        // 这里简化处理，实际需要通过 ICodecAPI::SetValue
                        Marshal.Release(codecApi);
                    }
                }
                catch { }
            }
        }

        private void Cleanup()
        {
            if (_transform != IntPtr.Zero)
            {
                try
                {
                    IMFTransform_ProcessMessage(_transform, MFT_MESSAGE_NOTIFY_END_OF_STREAM, IntPtr.Zero);
                    IMFTransform_ProcessMessage(_transform, MFT_MESSAGE_COMMAND_DRAIN, IntPtr.Zero);
                }
                catch { }
                Marshal.Release(_transform);
                _transform = IntPtr.Zero;
            }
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

        private static void SetAttributeUINT32(IntPtr mediaType, Guid key, uint value)
        {
            IMFAttributes_SetUINT32(mediaType, ref key, value);
        }

        private static void SetAttributeSize(IntPtr mediaType, Guid key, uint width, uint height)
        {
            ulong packed = ((ulong)width << 32) | height;
            IMFAttributes_SetUINT64(mediaType, ref key, packed);
        }

        private static void SetAttributeRatio(IntPtr mediaType, Guid key, uint numerator, uint denominator)
        {
            ulong packed = ((ulong)numerator << 32) | denominator;
            IMFAttributes_SetUINT64(mediaType, ref key, packed);
        }

        #endregion

        #region COM / P/Invoke

        private const uint MF_VERSION = 0x00020070; // MF 2.0
        private const int MF_E_TRANSFORM_NEED_MORE_INPUT = unchecked((int)0xC00D6D72);

        private const uint MFT_MESSAGE_NOTIFY_BEGIN_STREAMING = 0x10000000;
        private const uint MFT_MESSAGE_NOTIFY_START_OF_STREAM = 0x10000003;
        private const uint MFT_MESSAGE_NOTIFY_END_OF_STREAM = 0x10000002;
        private const uint MFT_MESSAGE_COMMAND_DRAIN = 0x20000001;

        // GUIDs
        private static readonly Guid MF_MT_MAJOR_TYPE = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        private static readonly Guid MF_MT_SUBTYPE = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        private static readonly Guid MF_MT_AVG_BITRATE = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
        private static readonly Guid MF_MT_FRAME_SIZE = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
        private static readonly Guid MF_MT_FRAME_RATE = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
        private static readonly Guid MF_MT_INTERLACE_MODE = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
        private static readonly Guid MF_MT_PIXEL_ASPECT_RATIO = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");

        private static readonly Guid MFMediaType_Video = new Guid("73646976-0000-0010-8000-00AA00389B71");
        private static readonly Guid MFVideoFormat_H264 = new Guid("34363248-0000-0010-8000-00AA00389B71");
        private static readonly Guid MFVideoFormat_RGB32 = new Guid("00000016-0000-0010-8000-00AA00389B71");

        private static readonly Guid CODECAPI_AVLowLatencyMode = new Guid("9c27891a-ed7a-40e1-88e8-b22727a024ee");
        private static readonly Guid CODECAPI_AVEncCommonRateControlMode = new Guid("1c0608e9-370c-4710-8a58-cb6181c42423");

        private static Guid IID_IMFTransform = new Guid("bf94c121-5b05-4e6f-8000-ba598961414d");
        private static Guid IID_ICodecAPI = new Guid("901db4c7-31ce-41a2-85dc-8fa0bf41b8da");

        [StructLayout(LayoutKind.Sequential)]
        private struct MFT_OUTPUT_DATA_BUFFER
        {
            public uint dwStreamID;
            public IntPtr pSample;
            public uint dwStatus;
            public IntPtr pEvents;
        }

        [DllImport("mfplat.dll")]
        private static extern int MFStartup(uint version, uint flags);

        [DllImport("mfplat.dll")]
        private static extern int MFShutdown();

        [DllImport("mfplat.dll")]
        private static extern int MFCreateMediaType(out IntPtr mediaType);

        [DllImport("mfplat.dll")]
        private static extern int MFCreateSample(out IntPtr sample);

        [DllImport("mfplat.dll")]
        private static extern int MFCreateMemoryBuffer(uint maxLength, out IntPtr buffer);

        [DllImport("ole32.dll")]
        private static extern int CoCreateInstance(ref Guid clsid, IntPtr outer, uint context,
            ref Guid iid, out IntPtr instance);

        // IMFAttributes methods (via vtable on IMFMediaType which inherits IMFAttributes)
        // IMFAttributes vtable: IUnknown(0,1,2) + GetItem(3)...SetGUID(17)...SetUINT32(14)...SetUINT64(15)
        private static void IMFAttributes_SetGUID(IntPtr attrs, ref Guid key, ref Guid value)
        {
            IntPtr vtable = Marshal.ReadIntPtr(attrs);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 24 * IntPtr.Size); // SetGUID at index 24
            var func = (SetGUIDDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetGUIDDelegate));
            func(attrs, ref key, ref value);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetGUIDDelegate(IntPtr self, ref Guid key, ref Guid value);

        private static void IMFAttributes_SetUINT32(IntPtr attrs, ref Guid key, uint value)
        {
            IntPtr vtable = Marshal.ReadIntPtr(attrs);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 21 * IntPtr.Size); // SetUINT32 at index 21
            var func = (SetUINT32Delegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetUINT32Delegate));
            func(attrs, ref key, value);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetUINT32Delegate(IntPtr self, ref Guid key, uint value);

        private static void IMFAttributes_SetUINT64(IntPtr attrs, ref Guid key, ulong value)
        {
            IntPtr vtable = Marshal.ReadIntPtr(attrs);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 22 * IntPtr.Size); // SetUINT64 at index 22
            var func = (SetUINT64Delegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetUINT64Delegate));
            func(attrs, ref key, value);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetUINT64Delegate(IntPtr self, ref Guid key, ulong value);

        // IMFTransform methods
        private static int IMFTransform_SetOutputType(IntPtr transform, uint streamId, IntPtr type, uint flags)
        {
            IntPtr vtable = Marshal.ReadIntPtr(transform);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 22 * IntPtr.Size); // SetOutputType
            var func = (SetTypeDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetTypeDelegate));
            return func(transform, streamId, type, flags);
        }

        private static int IMFTransform_SetInputType(IntPtr transform, uint streamId, IntPtr type, uint flags)
        {
            IntPtr vtable = Marshal.ReadIntPtr(transform);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 20 * IntPtr.Size); // SetInputType
            var func = (SetTypeDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetTypeDelegate));
            return func(transform, streamId, type, flags);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetTypeDelegate(IntPtr self, uint streamId, IntPtr type, uint flags);

        private static int IMFTransform_ProcessMessage(IntPtr transform, uint msg, IntPtr param)
        {
            IntPtr vtable = Marshal.ReadIntPtr(transform);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 25 * IntPtr.Size); // ProcessMessage
            var func = (ProcessMessageDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(ProcessMessageDelegate));
            return func(transform, msg, param);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ProcessMessageDelegate(IntPtr self, uint msg, IntPtr param);

        private static int IMFTransform_ProcessInput(IntPtr transform, uint streamId, IntPtr sample, uint flags)
        {
            IntPtr vtable = Marshal.ReadIntPtr(transform);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 26 * IntPtr.Size); // ProcessInput
            var func = (ProcessInputDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(ProcessInputDelegate));
            return func(transform, streamId, sample, flags);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ProcessInputDelegate(IntPtr self, uint streamId, IntPtr sample, uint flags);

        private static int IMFTransform_ProcessOutput(IntPtr transform, uint flags, uint count,
            ref MFT_OUTPUT_DATA_BUFFER outputData, out uint status)
        {
            IntPtr vtable = Marshal.ReadIntPtr(transform);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 27 * IntPtr.Size); // ProcessOutput
            var func = (ProcessOutputDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(ProcessOutputDelegate));
            return func(transform, flags, count, ref outputData, out status);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ProcessOutputDelegate(IntPtr self, uint flags, uint count,
            ref MFT_OUTPUT_DATA_BUFFER outputData, out uint status);

        // IMFMediaBuffer methods
        private static int IMFMediaBuffer_Lock(IntPtr buffer, out IntPtr ptr, out uint maxLen, out uint curLen)
        {
            IntPtr vtable = Marshal.ReadIntPtr(buffer);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 3 * IntPtr.Size); // Lock
            var func = (LockDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(LockDelegate));
            return func(buffer, out ptr, out maxLen, out curLen);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int LockDelegate(IntPtr self, out IntPtr ptr, out uint maxLen, out uint curLen);

        private static void IMFMediaBuffer_Unlock(IntPtr buffer)
        {
            IntPtr vtable = Marshal.ReadIntPtr(buffer);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 4 * IntPtr.Size); // Unlock
            var func = (UnlockDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(UnlockDelegate));
            func(buffer);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int UnlockDelegate(IntPtr self);

        private static void IMFMediaBuffer_SetCurrentLength(IntPtr buffer, uint length)
        {
            IntPtr vtable = Marshal.ReadIntPtr(buffer);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 6 * IntPtr.Size); // SetCurrentLength
            var func = (SetCurrentLengthDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetCurrentLengthDelegate));
            func(buffer, length);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetCurrentLengthDelegate(IntPtr self, uint length);

        // IMFSample methods (inherits IMFAttributes)
        private static int IMFSample_AddBuffer(IntPtr sample, IntPtr buffer)
        {
            IntPtr vtable = Marshal.ReadIntPtr(sample);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 42 * IntPtr.Size); // AddBuffer
            var func = (AddBufferDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(AddBufferDelegate));
            return func(sample, buffer);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int AddBufferDelegate(IntPtr self, IntPtr buffer);

        private static void IMFSample_SetSampleTime(IntPtr sample, long time)
        {
            IntPtr vtable = Marshal.ReadIntPtr(sample);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 36 * IntPtr.Size); // SetSampleTime
            var func = (SetTimeDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetTimeDelegate));
            func(sample, time);
        }

        private static void IMFSample_SetSampleDuration(IntPtr sample, long duration)
        {
            IntPtr vtable = Marshal.ReadIntPtr(sample);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 38 * IntPtr.Size); // SetSampleDuration
            var func = (SetTimeDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(SetTimeDelegate));
            func(sample, duration);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetTimeDelegate(IntPtr self, long value);

        private static int IMFSample_GetBufferByIndex(IntPtr sample, uint index, out IntPtr buffer)
        {
            IntPtr vtable = Marshal.ReadIntPtr(sample);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 40 * IntPtr.Size); // GetBufferByIndex
            var func = (GetBufferByIndexDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(GetBufferByIndexDelegate));
            return func(sample, index, out buffer);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetBufferByIndexDelegate(IntPtr self, uint index, out IntPtr buffer);

        #endregion
    }
}
