using System;

namespace UsbMonitor
{
    /// <summary>
    /// Windows implementation wrapping the existing Win32 DeviceChangeManager.
    /// </summary>
    internal sealed class WindowsUsbBackend : IUsbMonitorBackend
    {
        private readonly IntPtr _windowHandle;
        private readonly DeviceChangeManager _deviceChangeManager = new();

        public WindowsUsbBackend(IUsbMonitorEvents events, IntPtr windowHandle)
        {
            _windowHandle = windowHandle;
        }

        public void Start()
        {
            if (_windowHandle != IntPtr.Zero)
            {
                _deviceChangeManager.Register(_windowHandle);
            }
        }

        public void Stop()
        {
            _deviceChangeManager.Unregister();
        }

        public void Dispose()
        {
            Stop();
        }
    }
}

