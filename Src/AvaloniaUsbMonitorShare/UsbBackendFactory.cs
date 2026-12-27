using System;

namespace UsbMonitor
{
    /// <summary>
    /// Defines a platform-specific backend for monitoring USB device changes.
    /// </summary>
    public interface IUsbMonitorBackend : IDisposable
    {
        /// <summary>
        /// Starts listening for USB device notifications.
        /// </summary>
        void Start();

        /// <summary>
        /// Stops listening for USB device notifications.
        /// </summary>
        void Stop();
    }

    /// <summary>
    /// Factory for creating the appropriate USB monitor backend for the current operating system.
    /// </summary>
    internal static class UsbBackendFactory
    {
        public static IUsbMonitorBackend Create(IUsbMonitorEvents events, IntPtr windowHandle)
        {
            if (OperatingSystem.IsWindows())
                return new WindowsUsbBackend(events, windowHandle);

            if (OperatingSystem.IsLinux())
                return new LinuxUsbBackend(events);

            if (OperatingSystem.IsMacOS())
                return new MacUsbBackend(events);

            throw new PlatformNotSupportedException("The current operating system is not supported for USB monitoring.");
        }
    }
}

