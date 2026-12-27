using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Metadata;

[assembly: XmlnsDefinition("https://github.com", "UsbMonitor")]

namespace UsbMonitor
{
    /// <summary>
    /// Cross-platform Avalonia Window with built-in USB device monitoring for Windows, Linux, and macOS.
    /// </summary>
    public class UsbMonitorWindow : Window, IUsbMonitorCommands, IUsbMonitorEvents, IUsbMonitorOverrides
    {
        private IUsbMonitorBackend? _backend;

        /// <summary>
        /// Ensures the window uses the default Avalonia Window control theme.
        /// </summary>
        protected override Type StyleKeyOverride => typeof(Window);

        #region IUsbMonitorEvents

        /// <summary>
        /// Event raised for USB OEM notifications.
        /// </summary>
        public event EventHandler<UsbEventOemArgs>? UsbOem;

        /// <summary>
        /// Event raised for USB Volume notifications.
        /// </summary>
        public event EventHandler<UsbEventVolumeArgs>? UsbVolume;

        /// <summary>
        /// Event raised for USB Port notifications.
        /// </summary>
        public event EventHandler<UsbEventPortArgs>? UsbPort;

        /// <summary>
        /// Event raised for USB Device Interface notifications.
        /// </summary>
        public event EventHandler<UsbEventDeviceInterfaceArgs>? UsbDeviceInterface;

        /// <summary>
        /// Event raised for USB Handle notifications.
        /// </summary>
        public event EventHandler<UsbEventHandleArgs>? UsbHandle;

        /// <summary>
        /// Event raised when any USB device state changes.
        /// </summary>
        public event EventHandler<UsbEventArgs>? UsbChanged;

        /// <inheritdoc />
        public void CallUsbOem(object sender, UsbEventOemArgs args) => UsbOem?.Invoke(sender, args);

        /// <inheritdoc />
        public void CallUsbVolumem(object sender, UsbEventVolumeArgs args) => UsbVolume?.Invoke(sender, args);

        /// <inheritdoc />
        public void CallUsbPort(object sender, UsbEventPortArgs args) => UsbPort?.Invoke(sender, args);

        /// <inheritdoc />
        public void CallUsbDeviceInterface(object sender, UsbEventDeviceInterfaceArgs args) => UsbDeviceInterface?.Invoke(sender, args);

        /// <inheritdoc />
        public void CallUsbHandle(object sender, UsbEventHandleArgs args) => UsbHandle?.Invoke(sender, args);

        /// <inheritdoc />
        public void CallUsbChanged(object sender, UsbEventArgs args) => UsbChanged?.Invoke(sender, args);

        #endregion

        #region IUsbMonitorOverrides

        /// <summary>
        /// Override to handle USB OEM notifications.
        /// </summary>
        public virtual void OnUsbOem(UsbEventOemArgs args) { }

        /// <summary>
        /// Override to handle USB Volume notifications.
        /// </summary>
        public virtual void OnUsbVolume(UsbEventVolumeArgs args) { }

        /// <summary>
        /// Override to handle USB Port notifications.
        /// </summary>
        public virtual void OnUsbPort(UsbEventPortArgs args) { }

        /// <summary>
        /// Override to handle USB Device Interface notifications.
        /// </summary>
        public virtual void OnUsbInterface(UsbEventDeviceInterfaceArgs args) { }

        /// <summary>
        /// Override to handle USB Handle notifications.
        /// </summary>
        public virtual void OnUsbHandle(UsbEventHandleArgs args) { }

        /// <summary>
        /// Override to handle general USB change notifications.
        /// </summary>
        public virtual void OnUsbChanged(UsbEventArgs args) { }

        #endregion

        #region IUsbMonitorCommands

        /// <summary>
        /// Defines the <see cref="UsbChangedCommand"/> property.
        /// </summary>
        public static readonly StyledProperty<ICommand?> UsbChangedCommandProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, ICommand?>(nameof(UsbChangedCommand));

        /// <summary>
        /// Command executed when a USB device state changes.
        /// </summary>
        public ICommand? UsbChangedCommand
        {
            get => GetValue(UsbChangedCommandProperty);
            set => SetValue(UsbChangedCommandProperty, value);
        }

        /// <summary>
        /// Defines the <see cref="UsbOemCommand"/> property.
        /// </summary>
        public static readonly StyledProperty<ICommand?> UsbOemCommandProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, ICommand?>(nameof(UsbOemCommand));

        /// <summary>
        /// Command executed for USB OEM notifications.
        /// </summary>
        public ICommand? UsbOemCommand
        {
            get => GetValue(UsbOemCommandProperty);
            set => SetValue(UsbOemCommandProperty, value);
        }

        /// <summary>
        /// Defines the <see cref="UsbVolumeCommand"/> property.
        /// </summary>
        public static readonly StyledProperty<ICommand?> UsbVolumeCommandProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, ICommand?>(nameof(UsbVolumeCommand));

        /// <summary>
        /// Command executed for USB Volume notifications.
        /// </summary>
        public ICommand? UsbVolumeCommand
        {
            get => GetValue(UsbVolumeCommandProperty);
            set => SetValue(UsbVolumeCommandProperty, value);
        }

        /// <summary>
        /// Defines the <see cref="UsbPortCommand"/> property.
        /// </summary>
        public static readonly StyledProperty<ICommand?> UsbPortCommandProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, ICommand?>(nameof(UsbPortCommand));

        /// <summary>
        /// Command executed for USB Port notifications.
        /// </summary>
        public ICommand? UsbPortCommand
        {
            get => GetValue(UsbPortCommandProperty);
            set => SetValue(UsbPortCommandProperty, value);
        }

        /// <summary>
        /// Defines the <see cref="UsbDeviceInterfaceCommand"/> property.
        /// </summary>
        public static readonly StyledProperty<ICommand?> UsbDeviceInterfaceCommandProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, ICommand?>(nameof(UsbDeviceInterfaceCommand));

        /// <summary>
        /// Command executed for USB Device Interface notifications.
        /// </summary>
        public ICommand? UsbDeviceInterfaceCommand
        {
            get => GetValue(UsbDeviceInterfaceCommandProperty);
            set => SetValue(UsbDeviceInterfaceCommandProperty, value);
        }

        /// <summary>
        /// Defines the <see cref="UsbHandleCommand"/> property.
        /// </summary>
        public static readonly StyledProperty<ICommand?> UsbHandleCommandProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, ICommand?>(nameof(UsbHandleCommand));

        /// <summary>
        /// Command executed for USB Handle notifications.
        /// </summary>
        public ICommand? UsbHandleCommand
        {
            get => GetValue(UsbHandleCommandProperty);
            set => SetValue(UsbHandleCommandProperty, value);
        }

        #endregion

        /// <summary>
        /// Defines the <see cref="UsbNotification"/> property.
        /// </summary>
        public static readonly StyledProperty<bool> UsbNotificationProperty =
            AvaloniaProperty.Register<UsbMonitorWindow, bool>(nameof(UsbNotification), defaultValue: true);

        /// <summary>
        /// Gets or sets a value indicating whether USB notifications are enabled.
        /// </summary>
        public bool UsbNotification
        {
            get => GetValue(UsbNotificationProperty);
            set => SetValue(UsbNotificationProperty, value);
        }

        static UsbMonitorWindow()
        {
            UsbNotificationProperty.Changed.AddClassHandler<UsbMonitorWindow>((window, e) =>
            {
                if (e.NewValue is bool enabled)
                {
                    if (enabled) window.Start();
                    else window.Stop();
                }
            });
        }

        /// <inheritdoc />
        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);

            if (_backend == null)
            {
                IntPtr hwnd = IntPtr.Zero;

                if (OperatingSystem.IsWindows())
                {
                    hwnd = this.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
                }

                _backend = UsbBackendFactory.Create(this, hwnd);
            }

            if (UsbNotification)
            {
                Start();
            }
        }

        /// <inheritdoc />
        protected override void OnClosed(EventArgs e)
        {
            _backend?.Dispose();
            _backend = null;
            base.OnClosed(e);
        }

        /// <summary>
        /// Enables USB device notifications.
        /// </summary>
        public void Start() => _backend?.Start();

        /// <summary>
        /// Disables USB device notifications.
        /// </summary>
        public void Stop() => _backend?.Stop();
    }
}
