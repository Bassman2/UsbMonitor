using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Metadata;

[assembly: XmlnsDefinition("https://github.com", "UsbMonitor")]

namespace UsbMonitor
{
    public class UsbMonitorWindow : Window, IUsbMonitorCommands, IUsbMonitorEvents, IUsbMonitorOverrides
    {
        private IntPtr windowHandle;
        private DeviceChangeManager deviceChangeManager = new DeviceChangeManager();

        // Styling-Key beibehalten, damit das Fenster wie ein normales Avalonia-Window gerendert wird
        protected override Type StyleKeyOverride => typeof(Window);

        #region IUsbMonitorEvents
        public event EventHandler<UsbEventOemArgs>? UsbOem;
        public event EventHandler<UsbEventVolumeArgs>? UsbVolume;
        public event EventHandler<UsbEventPortArgs>? UsbPort;
        public event EventHandler<UsbEventDeviceInterfaceArgs>? UsbDeviceInterface;
        public event EventHandler<UsbEventHandleArgs>? UsbHandle;
        public event EventHandler<UsbEventArgs>? UsbChanged;

        public void CallUsbOem(object sender, UsbEventOemArgs args) => UsbOem?.Invoke(sender, args);
        public void CallUsbVolumem(object sender, UsbEventVolumeArgs args) => UsbVolume?.Invoke(sender, args);
        public void CallUsbPort(object sender, UsbEventPortArgs args) => UsbPort?.Invoke(sender, args);
        public void CallUsbDeviceInterface(object sender, UsbEventDeviceInterfaceArgs args) => UsbDeviceInterface?.Invoke(sender, args);
        public void CallUsbHandle(object sender, UsbEventHandleArgs args) => UsbHandle?.Invoke(sender, args);
        public void CallUsbChanged(object sender, UsbEventArgs args) => UsbChanged?.Invoke(sender, args);
        #endregion

        #region IUsbMonitorOverrides
        public virtual void OnUsbOem(UsbEventOemArgs args) { }
        public virtual void OnUsbVolume(UsbEventVolumeArgs args) { }
        public virtual void OnUsbPort(UsbEventPortArgs args) { }
        public virtual void OnUsbInterface(UsbEventDeviceInterfaceArgs args) { }
        public virtual void OnUsbHandle(UsbEventHandleArgs args) { }
        public virtual void OnUsbChanged(UsbEventArgs args) { }
        #endregion

        #region IUsbMonitorCommands (StyledProperties statt DependencyProperties)
        public static readonly StyledProperty<ICommand?> UsbChangedCommandProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, ICommand?>(nameof(UsbChangedCommand));

        public ICommand? UsbChangedCommand
        {
            get => GetValue(UsbChangedCommandProperty);
            set => SetValue(UsbChangedCommandProperty, value);
        }

        public static readonly StyledProperty<ICommand?> UsbOemCommandProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, ICommand?>(nameof(UsbOemCommand));

        public ICommand? UsbOemCommand
        {
            get => GetValue(UsbOemCommandProperty);
            set => SetValue(UsbOemCommandProperty, value);
        }

        public static readonly StyledProperty<ICommand?> UsbVolumeCommandProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, ICommand?>(nameof(UsbVolumeCommand));

        public ICommand? UsbVolumeCommand
        {
            get => GetValue(UsbVolumeCommandProperty);
            set => SetValue(UsbVolumeCommandProperty, value);
        }

        public static readonly StyledProperty<ICommand?> UsbPortCommandProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, ICommand?>(nameof(UsbPortCommand));

        public ICommand? UsbPortCommand
        {
            get => GetValue(UsbPortCommandProperty);
            set => SetValue(UsbPortCommandProperty, value);
        }

        public static readonly StyledProperty<ICommand?> UsbDeviceInterfaceCommandProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, ICommand?>(nameof(UsbDeviceInterfaceCommand));

        public ICommand? UsbDeviceInterfaceCommand
        {
            get => GetValue(UsbDeviceInterfaceCommandProperty);
            set => SetValue(UsbDeviceInterfaceCommandProperty, value);
        }

        public static readonly StyledProperty<ICommand?> UsbHandleCommandProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, ICommand?>(nameof(UsbHandleCommand));

        public ICommand? UsbHandleCommand
        {
            get => GetValue(UsbHandleCommandProperty);
            set => SetValue(UsbHandleCommandProperty, value);
        }
        #endregion

        public static readonly StyledProperty<bool> UsbNotificationProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, bool>(nameof(UsbNotification), defaultValue: true);

        public bool UsbNotification
        {
            get => GetValue(UsbNotificationProperty);
            set => SetValue(UsbNotificationProperty, value);
        }

        static UsbMonitorWindow()
        {
            // PropertyChanged-Handler für UsbNotification
            UsbNotificationProperty.Changed.AddClassHandler<UsbMonitorWindow>((window, e) =>
            {
                if (e.NewValue is bool value)
                {
                    if (value) window.Start();
                    else window.Stop();
                }
            });
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            var platformHandle = this.TryGetPlatformHandle();
            if (platformHandle != null)
            {
                this.windowHandle = platformHandle.Handle;
            }

            Win32Properties.AddWndProcHookCallback(this, WndProcHook);

            if (this.UsbNotification)
            {
                Start();
            }
        }

        public void Start()
        {
            if (this.windowHandle != IntPtr.Zero)
            {
                this.deviceChangeManager.Register(this.windowHandle);
            }
        }

        public void Stop()
        {
            this.deviceChangeManager.Unregister();
        }

        private IntPtr WndProcHook(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            DeviceChangeManager.HwndHandler(this, hwnd, (int)msg, wParam, lParam);
            return IntPtr.Zero;
        }
    }
}
