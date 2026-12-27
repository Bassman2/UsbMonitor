using System;
using Avalonia.Controls;

namespace UsbMonitor
{
    public partial class UsbMonitorManager : IUsbMonitorEvents
    {
        public UsbMonitorManager(Window window, bool start = true)
        {
            // Plattform-Handle (HWND unter Windows) abrufen
            var platformHandle = window.TryGetPlatformHandle();
            if (platformHandle != null)
            {
                this.windowHandle = platformHandle.Handle;
            }

            // Win32 WndProc-Hook in Avalonia 11 registrieren
            Win32Properties.AddWndProcHookCallback(window, WndProcHook);

            if (start)
            {
                Start();
            }
        }

        private IntPtr WndProcHook(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            // Wichtig: In Avalonia ist 'msg' ein uint, in WPF ein int -> Cast auf (int)
            DeviceChangeManager.HwndHandler(this, hwnd, (int)msg, wParam, lParam);
            return IntPtr.Zero;
        }
    }
}

