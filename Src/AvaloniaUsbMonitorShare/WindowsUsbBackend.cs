using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace UsbMonitor
{
    /// <summary>
    /// Windows implementation using Win32 window subclassing (GWLP_WNDPROC) and DeviceChangeManager.
    /// Requires no external Avalonia.Win32 package reference.
    /// </summary>
    internal sealed unsafe partial class WindowsUsbBackend : IUsbMonitorBackend
    {
        private const int GWLP_WNDPROC = -4;

        private readonly IUsbMonitorEvents _events;
        private readonly IntPtr _windowHandle;
        private readonly DeviceChangeManager _deviceChangeManager = new();

        private IntPtr _previousWndProc;
        private GCHandle _selfHandle;
        private bool _isHooked;

        public WindowsUsbBackend(IUsbMonitorEvents events, IntPtr windowHandle)
        {
            _events = events;
            _windowHandle = windowHandle;
        }

        public void Start()
        {
            if (_windowHandle == IntPtr.Zero) return;

            InstallHook();
            _deviceChangeManager.Register(_windowHandle);
        }

        public void Stop()
        {
            _deviceChangeManager.Unregister();
            RemoveHook();
        }

        private void InstallHook()
        {
            if (_isHooked || _windowHandle == IntPtr.Zero) return;

            _selfHandle = GCHandle.Alloc(this);
            // Store the GCHandle inside the window's GWLP_USERDATA or map via thread-safe lookup
            WndProcRegistry.Register(_windowHandle, this);

            delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, IntPtr, IntPtr> hookPtr = &WndProcCallback;
            _previousWndProc = SetWindowLongPtr(_windowHandle, GWLP_WNDPROC, (IntPtr)hookPtr);
            _isHooked = true;
        }

        private void RemoveHook()
        {
            if (!_isHooked || _windowHandle == IntPtr.Zero) return;

            if (_previousWndProc != IntPtr.Zero)
            {
                SetWindowLongPtr(_windowHandle, GWLP_WNDPROC, _previousWndProc);
                _previousWndProc = IntPtr.Zero;
            }

            WndProcRegistry.Unregister(_windowHandle);

            if (_selfHandle.IsAllocated)
            {
                _selfHandle.Free();
            }

            _isHooked = false;
        }

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvStdcall) })]
        private static IntPtr WndProcCallback(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            if (WndProcRegistry.TryGet(hwnd, out WindowsUsbBackend? backend) && backend != null)
            {
                DeviceChangeManager.HwndHandler(backend._events, hwnd, (int)msg, wParam, lParam);
                return CallWindowProc(backend._previousWndProc, hwnd, msg, wParam, lParam);
            }

            return DefWindowProc(hwnd, msg, wParam, lParam);
        }

        public void Dispose()
        {
            Stop();
        }

        #region Native Win32 LibraryImport

        [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
        private static partial IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [LibraryImport("user32.dll", EntryPoint = "CallWindowProcW")]
        private static partial IntPtr CallWindowProc(IntPtr lpPrevWndFunc, IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [LibraryImport("user32.dll", EntryPoint = "DefWindowProcW")]
        private static partial IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        #endregion
    }

    /// <summary>
    /// Thread-safe registry mapping active window handles (HWND) to their WindowsUsbBackend instance.
    /// </summary>
    internal static class WndProcRegistry
    {
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<IntPtr, WindowsUsbBackend> _instances = new();

        public static void Register(IntPtr hwnd, WindowsUsbBackend backend) => _instances[hwnd] = backend;

        public static void Unregister(IntPtr hwnd) => _instances.TryRemove(hwnd, out _);

        public static bool TryGet(IntPtr hwnd, out WindowsUsbBackend? backend) => _instances.TryGetValue(hwnd, out backend);
    }
}
