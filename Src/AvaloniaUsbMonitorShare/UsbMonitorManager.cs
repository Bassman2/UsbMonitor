using System;
using Avalonia.Controls;

namespace UsbMonitor
{
    /// <summary>
    /// Cross-platform USB Monitor manager for Avalonia applications.
    /// </summary>
    public partial class UsbMonitorManager : IUsbMonitorEvents, IDisposable
    {
        private readonly IUsbMonitorBackend _backend;

        /// <summary>
        /// Initializes a new instance of the <see cref="UsbMonitorManager"/> class.
        /// </summary>
        /// <param name="window">Main window of the Avalonia application.</param>
        /// <param name="start">Enable USB notification on startup.</param>
        public UsbMonitorManager(Window window, bool start = true)
        {
            IntPtr hwnd = IntPtr.Zero;

            if (OperatingSystem.IsWindows())
            {
                hwnd = window.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
                //Win32Properties.AddWndProcHookCallback(window, WndProcHook);
            }

            _backend = UsbBackendFactory.Create(this, hwnd);

            if (start)
            {
                Start();
            }
        }

        ///// <summary>
        ///// Enables USB device notifications.
        ///// </summary>
        //public void Start() => _backend.Start();

        ///// <summary>
        ///// Disables USB device notifications.
        ///// </summary>
        //public void Stop() => _backend.Stop();

        /// <inheritdoc />
        public void Dispose()
        {
            _backend.Dispose();
            GC.SuppressFinalize(this);
        }

        private IntPtr WndProcHook(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            DeviceChangeManager.HwndHandler(this, hwnd, (int)msg, wParam, lParam);
            return IntPtr.Zero;
        }
    }
}
