using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Avalonia.Threading;

namespace UsbMonitor
{
    /// <summary>
    /// macOS implementation using IOKit and CoreFoundation RunLoop to monitor IOUSBDevice notifications.
    /// </summary>
    internal sealed unsafe partial class MacUsbBackend : IUsbMonitorBackend
    {
        private readonly IUsbMonitorEvents _events;
        private Thread? _runLoopThread;
        private IntPtr _runLoop;
        private IntPtr _notifyPort;
        private uint _addedIterator;
        private uint _removedIterator;
        private GCHandle _selfHandle;

        public MacUsbBackend(IUsbMonitorEvents events)
        {
            _events = events;
        }

        public void Start()
        {
            if (_runLoopThread != null) return;

            _selfHandle = GCHandle.Alloc(this);
            _runLoopThread = new Thread(RunLoopWorker)
            {
                IsBackground = true,
                Name = "MacUsbMonitorRunLoop"
            };
            _runLoopThread.Start();
        }

        public void Stop()
        {
            if (_runLoop != IntPtr.Zero)
            {
                CFRunLoopStop(_runLoop);
                _runLoop = IntPtr.Zero;
            }

            if (_selfHandle.IsAllocated)
            {
                _selfHandle.Free();
            }

            _runLoopThread = null;
        }

        private void RunLoopWorker()
        {
            _runLoop = CFRunLoopGetCurrent();
            _notifyPort = IONotificationPortCreate(IntPtr.Zero);
            IntPtr runLoopSource = IONotificationPortGetRunLoopSource(_notifyPort);
            CFRunLoopAddSource(_runLoop, runLoopSource, kCFRunLoopDefaultMode);

            IntPtr refCon = GCHandle.ToIntPtr(_selfHandle);

            // Register for device arrival (IOServiceMatching dictionary is consumed by IOServiceAddMatchingNotification)
            IntPtr matchAdded = IOServiceMatching("IOUSBDevice");
            IOServiceAddMatchingNotification(_notifyPort, "IOServiceFirstMatch", matchAdded, &OnDeviceNotification, refCon, out _addedIterator);
            DrainIterator(_addedIterator, notify: false, UsbDeviceChangeEvent.Arrival);

            // Register for device removal
            IntPtr matchRemoved = IOServiceMatching("IOUSBDevice");
            IOServiceAddMatchingNotification(_notifyPort, "IOServiceTerminate", matchRemoved, &OnDeviceNotification, refCon, out _removedIterator);
            DrainIterator(_removedIterator, notify: false, UsbDeviceChangeEvent.RemoveComplete);

            // Block and process notifications until CFRunLoopStop is called
            CFRunLoopRun();

            // Cleanup native resources
            if (_addedIterator != 0)
            {
                IOObjectRelease(_addedIterator);
                _addedIterator = 0;
            }

            if (_removedIterator != 0)
            {
                IOObjectRelease(_removedIterator);
                _removedIterator = 0;
            }

            if (_notifyPort != IntPtr.Zero)
            {
                IONotificationPortDestroy(_notifyPort);
                _notifyPort = IntPtr.Zero;
            }
        }

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnDeviceNotification(IntPtr refCon, uint iterator)
        {
            if (refCon != IntPtr.Zero && GCHandle.FromIntPtr(refCon).Target is MacUsbBackend backend)
            {
                var changeEvent = iterator == backend._addedIterator ? UsbDeviceChangeEvent.Arrival : UsbDeviceChangeEvent.RemoveComplete;
                backend.DrainIterator(iterator, notify: true, changeEvent);
            }
        }

        private void DrainIterator(uint iterator, bool notify, UsbDeviceChangeEvent changeEvent)
        {
            uint device;
            while ((device = IOIteratorNext(iterator)) != 0)
            {
                if (notify)
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        _events.CallUsbChanged(this, new UsbEventArgs(changeEvent));
                    });
                }

                IOObjectRelease(device);
            }
        }

        public void Dispose()
        {
            Stop();
        }

        #region Native IOKit & CoreFoundation LibraryImport

        private const string IOKitLib = "/System/Library/Frameworks/IOKit.framework/IOKit";
        private const string CoreFoundationLib = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

        private static readonly IntPtr kCFRunLoopDefaultMode = CFStringCreateWithCString(IntPtr.Zero, "kCFRunLoopDefaultMode", 0x08000100 /* kCFStringEncodingUTF8 */);

        [LibraryImport(IOKitLib)]
        private static partial IntPtr IONotificationPortCreate(IntPtr mainPort);

        [LibraryImport(IOKitLib)]
        private static partial void IONotificationPortDestroy(IntPtr notifyPort);

        [LibraryImport(IOKitLib)]
        private static partial IntPtr IONotificationPortGetRunLoopSource(IntPtr notifyPort);

        [LibraryImport(IOKitLib, StringMarshalling = StringMarshalling.Utf8)]
        private static partial IntPtr IOServiceMatching(string name);

        [LibraryImport(IOKitLib, StringMarshalling = StringMarshalling.Utf8)]
        private static partial int IOServiceAddMatchingNotification(
            IntPtr notifyPort,
            string notificationType,
            IntPtr matching,
            delegate* unmanaged[Cdecl]<IntPtr, uint, void> callback,
            IntPtr refCon,
            out uint notification);

        [LibraryImport(IOKitLib)]
        private static partial uint IOIteratorNext(uint iterator);

        [LibraryImport(IOKitLib)]
        private static partial int IOObjectRelease(uint obj);

        [LibraryImport(CoreFoundationLib)]
        private static partial IntPtr CFRunLoopGetCurrent();

        [LibraryImport(CoreFoundationLib)]
        private static partial void CFRunLoopAddSource(IntPtr rl, IntPtr source, IntPtr mode);

        [LibraryImport(CoreFoundationLib)]
        private static partial void CFRunLoopRun();

        [LibraryImport(CoreFoundationLib)]
        private static partial void CFRunLoopStop(IntPtr rl);

        [LibraryImport(CoreFoundationLib, StringMarshalling = StringMarshalling.Utf8)]
        private static partial IntPtr CFStringCreateWithCString(IntPtr alloc, string str, uint encoding);

        #endregion
    }
}
