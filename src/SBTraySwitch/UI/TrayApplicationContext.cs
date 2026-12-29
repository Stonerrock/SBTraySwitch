using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using SBTraySwitch.Localization;
using SBTraySwitch.Models;
using SBTraySwitch.Services;

namespace SBTraySwitch.UI;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly Control _uiInvoker;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _contextMenu;
    private readonly ToolStripMenuItem _menuHeader;
    private readonly ToolStripMenuItem _menuHeadphones;
    private readonly ToolStripMenuItem _menuSpeakers;
    private readonly ToolStripMenuItem _menuReconnect;
    private readonly ToolStripMenuItem _menuSettings;
    private readonly ToolStripMenuItem _menuExit;

    private readonly OsdOverlayForm _osdOverlay;
    private readonly SoundBlasterService _sbService;
    private readonly GlobalHotKeyService _hotKeyService;
    private readonly SingleInstanceIpc _ipc;

    private AppSettings _settings;
    private OutputMode _currentMode = OutputMode.Unknown;
    private bool _isConnected;
    private string? _lastError;
    private DateTime _lastSelfSwitchUtc = DateTime.MinValue;
    private SettingsForm? _openSettingsForm;

    private readonly Timer _balloonDelayTimer;
    private string _pendingBalloonTitle = string.Empty;
    private string _pendingBalloonText = string.Empty;

    private Icon? _currentTrayIcon;
    private OutputMode _renderedIconMode = OutputMode.Unknown;
    private bool _renderedIconConnected;
    private string? _renderedTooltip;
    private bool _disposed;

    public TrayApplicationContext(AppSettings settings, SingleInstanceIpc ipc, string? initialCommand)
    {
        _settings = settings;
        _ipc = ipc;
        Strings.SetLanguage(_settings.Language);

        // Hidden control solely to marshal background thread callbacks onto the WinForms UI thread.
        _uiInvoker = new Control();
        _ = _uiInvoker.Handle;

        _osdOverlay = new OsdOverlayForm();
        _sbService = new SoundBlasterService();
        _hotKeyService = new GlobalHotKeyService();

        _menuHeader = new ToolStripMenuItem
        {
            Enabled = false,
            Font = new Font(SystemFonts.MenuFont ?? SystemFonts.DefaultFont, FontStyle.Bold)
        };
        _menuHeadphones = new ToolStripMenuItem();
        _menuHeadphones.Click += (_, _) => SwitchTo(OutputMode.Headphones, showNotification: true);

        _menuSpeakers = new ToolStripMenuItem();
        _menuSpeakers.Click += (_, _) => SwitchTo(OutputMode.Speakers, showNotification: true);

        _menuReconnect = new ToolStripMenuItem();
        _menuReconnect.Click += (_, _) => ReconnectDevice();

        _menuSettings = new ToolStripMenuItem();
        _menuSettings.Click += (_, _) => ShowSettingsDialog();

        _menuExit = new ToolStripMenuItem();
        _menuExit.Click += (_, _) => ExitThread();

        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.AddRange(new ToolStripItem[]
        {
            _menuHeader,
            _menuHeadphones,
            _menuSpeakers,
            new ToolStripSeparator(),
            _menuReconnect,
            _menuSettings,
            new ToolStripSeparator(),
            _menuExit
        });

        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = _contextMenu,
            Visible = false
        };
        _notifyIcon.MouseClick += NotifyIcon_MouseClick;

        _balloonDelayTimer = new Timer { Interval = 150 };
        _balloonDelayTimer.Tick += (_, _) =>
        {
            _balloonDelayTimer.Stop();
            if (_disposed || !_notifyIcon.Visible)
            {
                return;
            }

            _notifyIcon.ShowBalloonTip(3000, _pendingBalloonTitle, _pendingBalloonText, ToolTipIcon.None);
        };

        _sbService.OutputModeChanged += OnSbOutputModeChanged;
        _hotKeyService.HotKeyPressed += (_, _) => ToggleOutput(showNotification: true);
        _ipc.CommandReceived += OnIpcCommandReceived;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;

        ApplyLocalization();

        // Initialize hardware before showing the tray icon so Windows caches the live
        // connected icon (instead of Disconnected) as the notification header icon.
        MarshalToUi(() =>
        {
            ConnectDevice(initialConnect: true);
            _notifyIcon.Visible = true;
            ApplyHotKeySetting(warnOnFailure: false);

            if (!string.IsNullOrWhiteSpace(initialCommand))
            {
                HandleCommand(initialCommand!);
            }
        });
    }

    private void NotifyIcon_MouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ToggleOutput(showNotification: true);
        }
    }

    private void OnIpcCommandReceived(object? sender, string command)
    {
        MarshalToUi(() => HandleCommand(command));
    }

    private void HandleCommand(string command)
    {
        switch (command)
        {
            case "toggle":
                ToggleOutput(showNotification: true);
                break;
            case "headphones":
                SwitchTo(OutputMode.Headphones, showNotification: true);
                break;
            case "speakers":
                SwitchTo(OutputMode.Speakers, showNotification: true);
                break;
            case "settings":
                ShowSettingsDialog();
                break;
            case "exit":
                ExitThread();
                break;
        }
    }

    private void OnSbOutputModeChanged(object? sender, OutputMode mode)
    {
        MarshalToUi(() =>
        {
            bool changed = _currentMode != mode;
            _currentMode = mode;
            _isConnected = true;
            _lastError = null;
            UpdateTrayVisuals();

            bool recentSelfSwitch = (DateTime.UtcNow - _lastSelfSwitchUtc).TotalMilliseconds < 650;
            if (changed && !recentSelfSwitch)
            {
                ShowSwitchNotification(_settings.NotificationStyle, mode, IsDirectModeActive(mode));
            }
        });
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode != PowerModes.Resume)
        {
            return;
        }

        Task.Run(async () =>
        {
            await Task.Delay(2000).ConfigureAwait(false);
            MarshalToUi(ReconnectDevice);
        });
    }

    private void ConnectDevice(bool initialConnect)
    {
        try
        {
            _sbService.Initialize(_settings.SoundBlasterDirectory, _settings.LastDeviceName);
            if (_sbService.ActiveDevice == null)
            {
                _isConnected = false;
                _currentMode = OutputMode.Unknown;
                _lastError = Strings.MenuNoDevice;
            }
            else
            {
                _settings.LastDeviceName = _sbService.ActiveDevice.DeviceName;
                if (initialConnect)
                {
                    // Persist discovered default device only when none was saved previously.
                    SettingsStore.Save(_settings);
                }

                _currentMode = _sbService.GetCurrentOutputMode();
                _isConnected = true;
                _lastError = null;
            }
        }
        catch (Exception ex)
        {
            _isConnected = false;
            _currentMode = OutputMode.Unknown;
            _lastError = ex.Message;
        }

        UpdateTrayVisuals();
    }

    private void ReconnectDevice()
    {
        try
        {
            if (_sbService.IsInitialized)
            {
                _sbService.RefreshDevices(_settings.LastDeviceName);
            }
            else
            {
                _sbService.Initialize(_settings.SoundBlasterDirectory, _settings.LastDeviceName);
            }

            if (_sbService.ActiveDevice != null)
            {
                _currentMode = _sbService.GetCurrentOutputMode();
                _isConnected = true;
                _lastError = null;
            }
            else
            {
                _isConnected = false;
                _currentMode = OutputMode.Unknown;
                _lastError = Strings.MenuNoDevice;
            }
        }
        catch (Exception ex)
        {
            _isConnected = false;
            _currentMode = OutputMode.Unknown;
            _lastError = ex.Message;
        }

        UpdateTrayVisuals();
    }

    private void ToggleOutput(bool showNotification)
    {
        if (!_isConnected || _sbService.ActiveDevice == null)
        {
            ReconnectDevice();
            if (!_isConnected)
            {
                ShowBalloonWarning(Strings.ErrorConnectFailed, _lastError ?? Strings.MenuNoDevice);
                return;
            }
        }

        try
        {
            _lastSelfSwitchUtc = DateTime.UtcNow;
            OutputMode newMode = _sbService.ToggleOutputMode(
                _settings.ManageDirectMode,
                _settings.HeadphonesDirectMode,
                _settings.SpeakersDirectMode);

            _currentMode = newMode;
            _lastError = null;
            UpdateTrayVisuals();

            if (showNotification)
            {
                ShowSwitchNotification(_settings.NotificationStyle, newMode, IsDirectModeActive(newMode));
            }
        }
        catch (Exception ex)
        {
            _isConnected = false;
            _lastError = ex.Message;
            UpdateTrayVisuals();
            ShowBalloonWarning(Strings.ErrorSwitchFailed, ex.Message);
        }
    }

    private void SwitchTo(OutputMode mode, bool showNotification)
    {
        if (!_isConnected || _sbService.ActiveDevice == null)
        {
            ReconnectDevice();
            if (!_isConnected)
            {
                ShowBalloonWarning(Strings.ErrorConnectFailed, _lastError ?? Strings.MenuNoDevice);
                return;
            }
        }

        try
        {
            _lastSelfSwitchUtc = DateTime.UtcNow;
            OutputMode result = _sbService.SetOutputMode(
                mode,
                _settings.ManageDirectMode,
                _settings.HeadphonesDirectMode,
                _settings.SpeakersDirectMode);

            _currentMode = result;
            _lastError = null;
            UpdateTrayVisuals();

            if (showNotification)
            {
                ShowSwitchNotification(_settings.NotificationStyle, result, IsDirectModeActive(result));
            }
        }
        catch (Exception ex)
        {
            _isConnected = false;
            _lastError = ex.Message;
            UpdateTrayVisuals();
            ShowBalloonWarning(Strings.ErrorSwitchFailed, ex.Message);
        }
    }

    private bool IsDirectModeActive(OutputMode mode)
    {
        if (!_settings.ManageDirectMode)
        {
            return false;
        }

        return mode == OutputMode.Headphones
            ? _settings.HeadphonesDirectMode
            : mode == OutputMode.Speakers && _settings.SpeakersDirectMode;
    }

    private void ShowSettingsDialog()
    {
        if (_openSettingsForm != null)
        {
            _openSettingsForm.Activate();
            return;
        }

        using var form = new SettingsForm(
            _settings,
            _sbService,
            previewStyle =>
            {
                OutputMode previewMode = _currentMode == OutputMode.Unknown ? OutputMode.Headphones : _currentMode;
                ShowSwitchNotification(previewStyle, previewMode, IsDirectModeActive(previewMode));
            });

        _openSettingsForm = form;
        try
        {
            if (form.ShowDialog() == DialogResult.OK)
            {
                string previousDir = _settings.SoundBlasterDirectory;
                string previousDevice = _settings.LastDeviceName;

                _settings = form.ResultSettings;
                SettingsStore.Save(_settings);

                try
                {
                    AutostartService.SetEnabled(form.ResultAutostart);
                }
                catch
                {
                    // Ignore registry write failure if blocked by policy.
                }

                Strings.SetLanguage(_settings.Language);
                ApplyLocalization();

                bool pathChanged = !string.Equals(previousDir, _settings.SoundBlasterDirectory, StringComparison.OrdinalIgnoreCase);
                bool deviceChanged = !string.Equals(previousDevice, _settings.LastDeviceName, StringComparison.OrdinalIgnoreCase);

                if (pathChanged || deviceChanged || !_isConnected)
                {
                    ConnectDevice(initialConnect: false);
                }
                else
                {
                    UpdateTrayVisuals();
                }

                ApplyHotKeySetting(warnOnFailure: true);
            }
        }
        finally
        {
            _openSettingsForm = null;
        }
    }

    private void ApplyHotKeySetting(bool warnOnFailure)
    {
        if (_settings.HotKeyEnabled && _settings.HotKeyKey != (int)Keys.None)
        {
            bool ok = _hotKeyService.Register(_settings.HotKeyModifiers, (Keys)_settings.HotKeyKey);
            if (!ok && warnOnFailure)
            {
                MessageBox.Show(Strings.HotKeyRegisterFailed, Strings.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        else
        {
            _hotKeyService.Unregister();
        }
    }

    private void ApplyLocalization()
    {
        _menuHeadphones.Text = Strings.Headphones;
        _menuSpeakers.Text = Strings.Speakers;
        _menuReconnect.Text = Strings.MenuReconnect;
        _menuSettings.Text = Strings.MenuSettings;
        _menuExit.Text = Strings.MenuExit;
    }

    private void UpdateTrayVisuals()
    {
        string deviceName = _sbService.ActiveDevice?.DeviceName ?? Strings.MenuNoDevice;
        string modeName = Strings.ModeDisplayName(_currentMode);

        _menuHeader.Text = _isConnected ? $"{deviceName} ({modeName})" : Strings.MenuNoDevice;
        _menuHeadphones.Checked = _isConnected && _currentMode == OutputMode.Headphones;
        _menuSpeakers.Checked = _isConnected && _currentMode == OutputMode.Speakers;
        _menuHeadphones.Enabled = _isConnected;
        _menuSpeakers.Enabled = _isConnected;

        // NotifyIcon.Text is limited to 63 characters on Windows.
        string tooltip = _isConnected
            ? Strings.TooltipFormat(deviceName, modeName)
            : Strings.TooltipError(_lastError ?? Strings.MenuNoDevice);

        if (tooltip.Length > 63)
        {
            tooltip = tooltip.Substring(0, 60) + "...";
        }

        if (_renderedTooltip != tooltip)
        {
            _notifyIcon.Text = tooltip;
            _renderedTooltip = tooltip;
        }

        if (_currentTrayIcon == null || _renderedIconMode != _currentMode || _renderedIconConnected != _isConnected)
        {
            Icon? previous = _currentTrayIcon;
            _currentTrayIcon = TrayIconRenderer.CreateTrayIcon(_currentMode, _isConnected, size: 32);
            _notifyIcon.Icon = _currentTrayIcon;
            _renderedIconMode = _currentMode;
            _renderedIconConnected = _isConnected;
            previous?.Dispose();
        }
    }

    private void ShowSwitchNotification(NotificationStyle style, OutputMode mode, bool directModeActive)
    {
        string modeName = Strings.ModeDisplayName(mode);

        switch (style)
        {
            case NotificationStyle.Osd:
                _osdOverlay.ShowStatus(mode, modeName, directModeActive);
                break;

            case NotificationStyle.WindowsBalloon:
                string deviceLabel = _sbService.ActiveDevice?.DeviceName ?? Strings.AppName;
                _pendingBalloonTitle = modeName;
                _pendingBalloonText = directModeActive
                    ? $"{deviceLabel} · {Strings.DirectModeBadge}"
                    : deviceLabel;
                _balloonDelayTimer.Stop();
                _balloonDelayTimer.Start();
                break;
        }
    }

    private void ShowBalloonWarning(string title, string message)
    {
        _notifyIcon.ShowBalloonTip(3000, title, message, ToolTipIcon.Warning);
    }

    private void MarshalToUi(Action action)
    {
        if (_disposed || _uiInvoker.IsDisposed)
        {
            return;
        }

        if (_uiInvoker.InvokeRequired)
        {
            try
            {
                _uiInvoker.BeginInvoke(action);
            }
            catch
            {
                // Ignore if shutting down.
            }
        }
        else
        {
            action();
        }
    }

    protected override void ExitThreadCore()
    {
        Dispose(true);
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (disposing)
        {
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            _sbService.OutputModeChanged -= OnSbOutputModeChanged;
            _ipc.CommandReceived -= OnIpcCommandReceived;

            _hotKeyService.Dispose();
            _sbService.Dispose();

            _balloonDelayTimer.Stop();
            _balloonDelayTimer.Dispose();

            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _currentTrayIcon?.Dispose();
            _currentTrayIcon = null;

            _contextMenu.Dispose();
            _osdOverlay.Dispose();
            _uiInvoker.Dispose();
        }

        base.Dispose(disposing);
    }
}
