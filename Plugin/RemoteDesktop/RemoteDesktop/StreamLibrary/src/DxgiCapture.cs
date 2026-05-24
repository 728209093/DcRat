using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Plugin.StreamLibrary.src
{
    /// <summary>
    /// DXGI Desktop Duplication API 抓屏实现。
    /// 直接从 GPU 帧缓冲区获取屏幕图像，CPU 占用极低。
    /// 需要 Windows 8+ 和 DirectX 11 支持。
    /// 如果初始化失败，调用方应回退到 GDI 抓屏。
    /// </summary>
    public class DxgiCapture : IDisposable
    {
        private IntPtr _device;
        private IntPtr _context;
        private IntPtr _duplication;
        private IntPtr _stagingTexture;
        private int _width;
        private int _height;
        private bool _initialized;
        private bool _disposed;
        private bool _frameAcquired;

        public int Width { get { return _width; } }
        public int Height { get { return _height; } }
        public bool IsInitialized { get { return _initialized; } }

        /// <summary>
        /// 初始化 DXGI 桌面复制
        /// </summary>
        /// <param name="outputIndex">显示器索引（0=主显示器）</param>
        /// <returns>是否初始化成功</returns>
        public bool Initialize(int outputIndex = 0)
        {
            try
            {
                // 创建 D3D11 设备
                IntPtr adapter = IntPtr.Zero;
                D3D_FEATURE_LEVEL featureLevel;
                int hr = D3D11CreateDevice(
                    adapter,
                    D3D_DRIVER_TYPE.D3D_DRIVER_TYPE_HARDWARE,
                    IntPtr.Zero,
                    0, // flags
                    null,
                    0,
                    D3D11_SDK_VERSION,
                    out _device,
                    out featureLevel,
                    out _context);

                if (hr < 0) return false;

                // 获取 DXGI Device
                Guid dxgiDeviceGuid = typeof(IDXGIDevice).GUID;
                IntPtr dxgiDevice;
                hr = Marshal.QueryInterface(_device, ref dxgiDeviceGuid, out dxgiDevice);
                if (hr < 0) { Cleanup(); return false; }

                // 获取 DXGI Adapter
                IntPtr dxgiAdapter;
                hr = IDXGIDevice_GetAdapter(dxgiDevice, out dxgiAdapter);
                Marshal.Release(dxgiDevice);
                if (hr < 0) { Cleanup(); return false; }

                // 获取 Output
                IntPtr dxgiOutput;
                hr = IDXGIAdapter_EnumOutputs(dxgiAdapter, outputIndex, out dxgiOutput);
                Marshal.Release(dxgiAdapter);
                if (hr < 0) { Cleanup(); return false; }

                // 获取 Output 描述以获取分辨率
                DXGI_OUTPUT_DESC outputDesc;
                hr = IDXGIOutput_GetDesc(dxgiOutput, out outputDesc);
                if (hr < 0) { Marshal.Release(dxgiOutput); Cleanup(); return false; }

                _width = outputDesc.DesktopCoordinates.Right - outputDesc.DesktopCoordinates.Left;
                _height = outputDesc.DesktopCoordinates.Bottom - outputDesc.DesktopCoordinates.Top;

                // QueryInterface 获取 IDXGIOutput1
                Guid output1Guid = typeof(IDXGIOutput1).GUID;
                IntPtr dxgiOutput1;
                hr = Marshal.QueryInterface(dxgiOutput, ref output1Guid, out dxgiOutput1);
                Marshal.Release(dxgiOutput);
                if (hr < 0) { Cleanup(); return false; }

                // 创建桌面复制
                hr = IDXGIOutput1_DuplicateOutput(dxgiOutput1, _device, out _duplication);
                Marshal.Release(dxgiOutput1);
                if (hr < 0) { Cleanup(); return false; }

                // 创建 Staging Texture 用于 CPU 读取
                CreateStagingTexture();

                _initialized = true;
                return true;
            }
            catch
            {
                Cleanup();
                return false;
            }
        }

        private void CreateStagingTexture()
        {
            D3D11_TEXTURE2D_DESC desc = new D3D11_TEXTURE2D_DESC();
            desc.Width = (uint)_width;
            desc.Height = (uint)_height;
            desc.MipLevels = 1;
            desc.ArraySize = 1;
            desc.Format = DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_UNORM;
            desc.SampleDesc.Count = 1;
            desc.SampleDesc.Quality = 0;
            desc.Usage = D3D11_USAGE.D3D11_USAGE_STAGING;
            desc.BindFlags = 0;
            desc.CPUAccessFlags = D3D11_CPU_ACCESS_FLAG.D3D11_CPU_ACCESS_READ;
            desc.MiscFlags = 0;

            int hr = ID3D11Device_CreateTexture2D(_device, ref desc, IntPtr.Zero, out _stagingTexture);
            if (hr < 0)
            {
                _stagingTexture = IntPtr.Zero;
            }
        }

        /// <summary>
        /// 捕获一帧屏幕到指定的 Bitmap 中
        /// </summary>
        /// <param name="bmp">目标 Bitmap（必须是 32bppRgb，尺寸匹配）</param>
        /// <returns>true=成功捕获新帧，false=无新帧或出错</returns>
        public bool CaptureFrame(Bitmap bmp)
        {
            if (!_initialized || _duplication == IntPtr.Zero || _stagingTexture == IntPtr.Zero)
                return false;

            IntPtr desktopResource = IntPtr.Zero;
            DXGI_OUTDUPL_FRAME_INFO frameInfo;

            try
            {
                // 释放上一帧
                if (_frameAcquired)
                {
                    IDXGIOutputDuplication_ReleaseFrame(_duplication);
                    _frameAcquired = false;
                }

                // 获取新帧（0ms 超时 = 非阻塞）
                int hr = IDXGIOutputDuplication_AcquireNextFrame(
                    _duplication, 0, out frameInfo, out desktopResource);

                if (hr == DXGI_ERROR_WAIT_TIMEOUT)
                    return false; // 没有新帧

                if (hr < 0)
                {
                    // 可能是 ACCESS_LOST，需要重新初始化
                    _initialized = false;
                    return false;
                }

                _frameAcquired = true;

                // 获取 ID3D11Texture2D 接口
                Guid texture2DGuid = typeof(ID3D11Texture2D).GUID;
                IntPtr desktopTexture;
                hr = Marshal.QueryInterface(desktopResource, ref texture2DGuid, out desktopTexture);
                Marshal.Release(desktopResource);
                desktopResource = IntPtr.Zero;

                if (hr < 0) return false;

                // 复制到 Staging Texture
                ID3D11DeviceContext_CopyResource(_context, _stagingTexture, desktopTexture);
                Marshal.Release(desktopTexture);

                // Map staging texture 以读取像素
                D3D11_MAPPED_SUBRESOURCE mapped;
                hr = ID3D11DeviceContext_Map(_context, _stagingTexture, 0,
                    D3D11_MAP.D3D11_MAP_READ, 0, out mapped);
                if (hr < 0) return false;

                try
                {
                    // 复制像素到 Bitmap
                    BitmapData bd = bmp.LockBits(
                        new Rectangle(0, 0, _width, _height),
                        ImageLockMode.WriteOnly,
                        PixelFormat.Format32bppRgb);

                    try
                    {
                        int dstStride = bd.Stride;
                        int srcStride = (int)mapped.RowPitch;

                        if (dstStride == srcStride)
                        {
                            // 步幅相同，一次性拷贝
                            NativeMethods.memcpy(bd.Scan0, mapped.pData, (uint)(_height * srcStride));
                        }
                        else
                        {
                            // 逐行拷贝
                            int copyBytes = Math.Min(dstStride, srcStride);
                            for (int y = 0; y < _height; y++)
                            {
                                IntPtr src = new IntPtr(mapped.pData.ToInt64() + y * srcStride);
                                IntPtr dst = new IntPtr(bd.Scan0.ToInt64() + y * dstStride);
                                NativeMethods.memcpy(dst, src, (uint)copyBytes);
                            }
                        }
                    }
                    finally
                    {
                        bmp.UnlockBits(bd);
                    }
                }
                finally
                {
                    ID3D11DeviceContext_Unmap(_context, _stagingTexture, 0);
                }

                return true;
            }
            catch
            {
                if (desktopResource != IntPtr.Zero)
                    Marshal.Release(desktopResource);
                return false;
            }
        }

        private void Cleanup()
        {
            if (_frameAcquired && _duplication != IntPtr.Zero)
            {
                try { IDXGIOutputDuplication_ReleaseFrame(_duplication); } catch { }
                _frameAcquired = false;
            }
            if (_stagingTexture != IntPtr.Zero) { Marshal.Release(_stagingTexture); _stagingTexture = IntPtr.Zero; }
            if (_duplication != IntPtr.Zero) { Marshal.Release(_duplication); _duplication = IntPtr.Zero; }
            if (_context != IntPtr.Zero) { Marshal.Release(_context); _context = IntPtr.Zero; }
            if (_device != IntPtr.Zero) { Marshal.Release(_device); _device = IntPtr.Zero; }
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

        #region COM Interop / P/Invoke

        private const int D3D11_SDK_VERSION = 7;
        private const int DXGI_ERROR_WAIT_TIMEOUT = unchecked((int)0x887A0027);

        private enum D3D_DRIVER_TYPE
        {
            D3D_DRIVER_TYPE_UNKNOWN = 0,
            D3D_DRIVER_TYPE_HARDWARE = 1,
            D3D_DRIVER_TYPE_REFERENCE = 2,
            D3D_DRIVER_TYPE_NULL = 3,
            D3D_DRIVER_TYPE_SOFTWARE = 4,
            D3D_DRIVER_TYPE_WARP = 5
        }

        private enum D3D_FEATURE_LEVEL
        {
            D3D_FEATURE_LEVEL_9_1 = 0x9100,
            D3D_FEATURE_LEVEL_9_2 = 0x9200,
            D3D_FEATURE_LEVEL_9_3 = 0x9300,
            D3D_FEATURE_LEVEL_10_0 = 0xa000,
            D3D_FEATURE_LEVEL_10_1 = 0xa100,
            D3D_FEATURE_LEVEL_11_0 = 0xb000,
            D3D_FEATURE_LEVEL_11_1 = 0xb100
        }

        private enum DXGI_FORMAT
        {
            DXGI_FORMAT_B8G8R8A8_UNORM = 87
        }

        private enum D3D11_USAGE
        {
            D3D11_USAGE_DEFAULT = 0,
            D3D11_USAGE_IMMUTABLE = 1,
            D3D11_USAGE_DYNAMIC = 2,
            D3D11_USAGE_STAGING = 3
        }

        private enum D3D11_CPU_ACCESS_FLAG : uint
        {
            D3D11_CPU_ACCESS_WRITE = 0x10000,
            D3D11_CPU_ACCESS_READ = 0x20000
        }

        private enum D3D11_MAP
        {
            D3D11_MAP_READ = 1,
            D3D11_MAP_WRITE = 2,
            D3D11_MAP_READ_WRITE = 3,
            D3D11_MAP_WRITE_DISCARD = 4,
            D3D11_MAP_WRITE_NO_OVERWRITE = 5
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DXGI_SAMPLE_DESC
        {
            public uint Count;
            public uint Quality;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct D3D11_TEXTURE2D_DESC
        {
            public uint Width;
            public uint Height;
            public uint MipLevels;
            public uint ArraySize;
            public DXGI_FORMAT Format;
            public DXGI_SAMPLE_DESC SampleDesc;
            public D3D11_USAGE Usage;
            public uint BindFlags;
            public D3D11_CPU_ACCESS_FLAG CPUAccessFlags;
            public uint MiscFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DXGI_OUTPUT_DESC
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public char[] DeviceName;
            public RECT DesktopCoordinates;
            public int AttachedToDesktop;
            public int Rotation;
            public IntPtr Monitor;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DXGI_OUTDUPL_FRAME_INFO
        {
            public long LastPresentTime;
            public long LastMouseUpdateTime;
            public uint AccumulatedFrames;
            public int RectsCoalesced;
            public int ProtectedContentMaskedOut;
            public DXGI_OUTDUPL_POINTER_POSITION PointerPosition;
            public uint TotalMetadataBufferSize;
            public uint PointerShapeBufferSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DXGI_OUTDUPL_POINTER_POSITION
        {
            public POINT Position;
            public int Visible;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X, Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct D3D11_MAPPED_SUBRESOURCE
        {
            public IntPtr pData;
            public uint RowPitch;
            public uint DepthPitch;
        }

        // COM Interface GUIDs
        [ComImport, Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDXGIDevice { }

        [ComImport, Guid("191cfac3-a341-470d-b26e-a864f428319c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDXGIOutput1 { }

        [ComImport, Guid("6007896c-3244-4afd-bf18-a6d3beda5023"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ID3D11Texture2D { }

        // D3D11CreateDevice
        [DllImport("d3d11.dll")]
        private static extern int D3D11CreateDevice(
            IntPtr pAdapter,
            D3D_DRIVER_TYPE DriverType,
            IntPtr Software,
            uint Flags,
            D3D_FEATURE_LEVEL[] pFeatureLevels,
            uint FeatureLevels,
            uint SDKVersion,
            out IntPtr ppDevice,
            out D3D_FEATURE_LEVEL pFeatureLevel,
            out IntPtr ppImmediateContext);

        // COM vtable calls via delegate
        // IDXGIDevice::GetAdapter (vtable index 7 for IDXGIDevice which inherits IUnknown(3) + IDXGIObject(4))
        private static int IDXGIDevice_GetAdapter(IntPtr device, out IntPtr adapter)
        {
            // IDXGIDevice vtable: IUnknown(0,1,2) + IDXGIObject(3,4,5,6) + GetAdapter(7)
            IntPtr vtable = Marshal.ReadIntPtr(device);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 7 * IntPtr.Size);
            var func = (GetAdapterDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(GetAdapterDelegate));
            return func(device, out adapter);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetAdapterDelegate(IntPtr self, out IntPtr adapter);

        // IDXGIAdapter::EnumOutputs (vtable index 7)
        private static int IDXGIAdapter_EnumOutputs(IntPtr adapter, int index, out IntPtr output)
        {
            // IDXGIAdapter vtable: IUnknown(0,1,2) + IDXGIObject(3,4,5,6) + EnumOutputs(7)
            IntPtr vtable = Marshal.ReadIntPtr(adapter);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 7 * IntPtr.Size);
            var func = (EnumOutputsDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(EnumOutputsDelegate));
            return func(adapter, index, out output);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int EnumOutputsDelegate(IntPtr self, int index, out IntPtr output);

        // IDXGIOutput::GetDesc (vtable index 7)
        private static int IDXGIOutput_GetDesc(IntPtr output, out DXGI_OUTPUT_DESC desc)
        {
            // IDXGIOutput vtable: IUnknown(0,1,2) + IDXGIObject(3,4,5,6) + GetDesc(7)
            IntPtr vtable = Marshal.ReadIntPtr(output);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 7 * IntPtr.Size);
            var func = (GetDescDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(GetDescDelegate));
            return func(output, out desc);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetDescDelegate(IntPtr self, out DXGI_OUTPUT_DESC desc);

        // IDXGIOutput1::DuplicateOutput (vtable index 22)
        private static int IDXGIOutput1_DuplicateOutput(IntPtr output1, IntPtr device, out IntPtr duplication)
        {
            // IDXGIOutput1 inherits IDXGIOutput which has many methods
            // IUnknown(3) + IDXGIObject(4) + IDXGIOutput(15) + DuplicateOutput(0) = index 22
            IntPtr vtable = Marshal.ReadIntPtr(output1);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 22 * IntPtr.Size);
            var func = (DuplicateOutputDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(DuplicateOutputDelegate));
            return func(output1, device, out duplication);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int DuplicateOutputDelegate(IntPtr self, IntPtr device, out IntPtr duplication);

        // IDXGIOutputDuplication::AcquireNextFrame (vtable index 3 + offset)
        private static int IDXGIOutputDuplication_AcquireNextFrame(IntPtr dup, int timeout,
            out DXGI_OUTDUPL_FRAME_INFO info, out IntPtr resource)
        {
            // IDXGIOutputDuplication: IUnknown(3) + GetDesc(3) + AcquireNextFrame(4)
            // Actually: IUnknown(0,1,2) + GetDesc(3) + AcquireNextFrame(4)
            IntPtr vtable = Marshal.ReadIntPtr(dup);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 4 * IntPtr.Size);
            var func = (AcquireNextFrameDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(AcquireNextFrameDelegate));
            return func(dup, timeout, out info, out resource);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int AcquireNextFrameDelegate(IntPtr self, int timeout,
            out DXGI_OUTDUPL_FRAME_INFO info, out IntPtr resource);

        // IDXGIOutputDuplication::ReleaseFrame (vtable index 14)
        private static void IDXGIOutputDuplication_ReleaseFrame(IntPtr dup)
        {
            // ReleaseFrame is at vtable index 14
            // IUnknown(0,1,2) + GetDesc(3) + AcquireNextFrame(4) + GetFrameDirtyRects(5)
            // + GetFrameMoveRects(6) + GetFramePointerShape(7) + MapDesktopSurface(8)
            // + UnMapDesktopSurface(9) + ReleaseFrame(10)
            // Actually let's use index 10 based on the IDXGIOutputDuplication interface
            IntPtr vtable = Marshal.ReadIntPtr(dup);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 10 * IntPtr.Size);
            var func = (ReleaseFrameDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(ReleaseFrameDelegate));
            func(dup);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ReleaseFrameDelegate(IntPtr self);

        // ID3D11Device::CreateTexture2D (vtable index 5)
        private static int ID3D11Device_CreateTexture2D(IntPtr device, ref D3D11_TEXTURE2D_DESC desc,
            IntPtr initialData, out IntPtr texture)
        {
            // ID3D11Device: IUnknown(0,1,2) + CreateBuffer(3) + CreateTexture1D(4) + CreateTexture2D(5)
            IntPtr vtable = Marshal.ReadIntPtr(device);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 5 * IntPtr.Size);
            var func = (CreateTexture2DDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(CreateTexture2DDelegate));
            return func(device, ref desc, initialData, out texture);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int CreateTexture2DDelegate(IntPtr self, ref D3D11_TEXTURE2D_DESC desc,
            IntPtr initialData, out IntPtr texture);

        // ID3D11DeviceContext::CopyResource (vtable index 47)
        private static void ID3D11DeviceContext_CopyResource(IntPtr context, IntPtr dst, IntPtr src)
        {
            IntPtr vtable = Marshal.ReadIntPtr(context);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 47 * IntPtr.Size);
            var func = (CopyResourceDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(CopyResourceDelegate));
            func(context, dst, src);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate void CopyResourceDelegate(IntPtr self, IntPtr dst, IntPtr src);

        // ID3D11DeviceContext::Map (vtable index 14)
        private static int ID3D11DeviceContext_Map(IntPtr context, IntPtr resource, uint subresource,
            D3D11_MAP mapType, uint mapFlags, out D3D11_MAPPED_SUBRESOURCE mapped)
        {
            IntPtr vtable = Marshal.ReadIntPtr(context);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 14 * IntPtr.Size);
            var func = (MapDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(MapDelegate));
            return func(context, resource, subresource, mapType, mapFlags, out mapped);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int MapDelegate(IntPtr self, IntPtr resource, uint subresource,
            D3D11_MAP mapType, uint mapFlags, out D3D11_MAPPED_SUBRESOURCE mapped);

        // ID3D11DeviceContext::Unmap (vtable index 15)
        private static void ID3D11DeviceContext_Unmap(IntPtr context, IntPtr resource, uint subresource)
        {
            IntPtr vtable = Marshal.ReadIntPtr(context);
            IntPtr funcPtr = Marshal.ReadIntPtr(vtable, 15 * IntPtr.Size);
            var func = (UnmapDelegate)Marshal.GetDelegateForFunctionPointer(funcPtr, typeof(UnmapDelegate));
            func(context, resource, subresource);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate void UnmapDelegate(IntPtr self, IntPtr resource, uint subresource);

        #endregion
    }
}
