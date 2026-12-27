using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace UsbMonitor
{
    /// <summary>
    /// Linux implementation using libudev to monitor USB subsystem events.
    /// </summary>
    internal sealed partial class LinuxUsbBackend : IUsbMonitorBackend
    {
        private readonly IUsbMonitorEvents _events;
        private CancellationTokenSource? _cts;
        private Task? _monitorTask;

        static LinuxUsbBackend()
        {
            NativeLibrary.SetDllImportResolver(typeof(LinuxUsbBackend).Assembly, ResolveLinuxLibrary);
        }

        public LinuxUsbBackend(IUsbMonitorEvents events)
        {
            _events = events;
        }

        private static IntPtr ResolveLinuxLibrary(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
        {
            if (libraryName == "libudev")
            {
                // 1. Standard unversioned symlink (available when dev packages are installed)
                if (NativeLibrary.TryLoad("libudev.so", assembly, searchPath, out IntPtr handle))
                    return handle;

                // 2. Standard runtime library on modern Linux distributions
                if (NativeLibrary.TryLoad("libudev.so.1", assembly, searchPath, out handle))
                    return handle;

                // 3. Fallback for legacy distributions
                if (NativeLibrary.TryLoad("libudev.so.0", assembly, searchPath, out handle))
                    return handle;
            }

            return IntPtr.Zero;
        }

        public void Start()
        {
            if (_monitorTask != null) return;

            _cts = new CancellationTokenSource();
            _monitorTask = Task.Run(() => MonitorLoop(_cts.Token));
        }

        public void Stop()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            _monitorTask = null;
        }

        private void MonitorLoop(CancellationToken token)
        {
            IntPtr udev = udev_new();
            if (udev == IntPtr.Zero) return;

            IntPtr monitor = udev_monitor_new_from_netlink(udev, "udev");
            if (monitor == IntPtr.Zero)
            {
                udev_unref(udev);
                return;
            }

            try
            {
                udev_monitor_filter_add_match_subsystem_devtype(monitor, "usb", "usb_device");
                udev_monitor_enable_receiving(monitor);
                int fd = udev_monitor_get_fd(monitor);

                while (!token.IsCancellationRequested)
                {
                    var pfd = new PollFd { fd = fd, events = 1 /* POLLIN */ };
                    int result = poll(ref pfd, 1, 500);

                    if (result > 0 && (pfd.revents & 1) != 0)
                    {
                        IntPtr device = udev_monitor_receive_device(monitor);
                        if (device != IntPtr.Zero)
                        {
                            try
                            {
                                string? action = Marshal.PtrToStringUTF8(udev_device_get_action(device));

                                if (action is "add" or "remove")
                                {
                                    // Optional: Retrieve device details if needed for UsbEventDeviceInterfaceArgs
                                    // string? vid = Marshal.PtrToStringUTF8(udev_device_get_sysattr_value(device, "idVendor"));
                                    // string? pid = Marshal.PtrToStringUTF8(udev_device_get_sysattr_value(device, "idProduct"));
                                    // string? devNode = Marshal.PtrToStringUTF8(udev_device_get_devnode(device));

                                    Dispatcher.UIThread.Post(() =>
                                    {
                                        _events.CallUsbChanged(this, new UsbEventArgs());
                                    });
                                }
                            }
                            finally
                            {
                                udev_device_unref(device);
                            }
                        }
                    }
                }
            }
            finally
            {
                udev_monitor_unref(monitor);
                udev_unref(udev);
            }
        }

        public void Dispose()
        {
            Stop();
        }

        #region Native libudev & libc LibraryImport

        [StructLayout(LayoutKind.Sequential)]
        private struct PollFd
        {
            public int fd;
            public short events;
            public short revents;
        }

        [LibraryImport("libc", SetLastError = true)]
        private static partial int poll(ref PollFd fds, uint nfds, int timeout);

        [LibraryImport("libudev")]
        private static partial IntPtr udev_new();

        [LibraryImport("libudev")]
        private static partial IntPtr udev_unref(IntPtr udev);

        [LibraryImport("libudev", StringMarshalling = StringMarshalling.Utf8)]
        private static partial IntPtr udev_monitor_new_from_netlink(IntPtr udev, string name);

        [LibraryImport("libudev")]
        private static partial IntPtr udev_monitor_unref(IntPtr udev_monitor);

        [LibraryImport("libudev", StringMarshalling = StringMarshalling.Utf8)]
        private static partial int udev_monitor_filter_add_match_subsystem_devtype(IntPtr udev_monitor, string subsystem, string devtype);

        [LibraryImport("libudev")]
        private static partial int udev_monitor_enable_receiving(IntPtr udev_monitor);

        [LibraryImport("libudev")]
        private static partial int udev_monitor_get_fd(IntPtr udev_monitor);

        [LibraryImport("libudev")]
        private static partial IntPtr udev_monitor_receive_device(IntPtr udev_monitor);

        [LibraryImport("libudev")]
        private static partial IntPtr udev_device_get_action(IntPtr udev_device);

        [LibraryImport("libudev")]
        private static partial IntPtr udev_device_get_devnode(IntPtr udev_device);

        [LibraryImport("libudev", StringMarshalling = StringMarshalling.Utf8)]
        private static partial IntPtr udev_device_get_sysattr_value(IntPtr udev_device, string sysattr);

        [LibraryImport("libudev")]
        private static partial IntPtr udev_device_unref(IntPtr udev_device);

        #endregion
    }
}
