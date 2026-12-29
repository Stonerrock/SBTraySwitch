using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SBTraySwitch.Localization;
using SBTraySwitch.Models;
using SBTraySwitch.Services;

namespace SBTraySwitch.UI;

public sealed class SettingsForm : Form
{
    private const float LabelColumnWidth = 200f;

    private readonly SoundBlasterService _sbService;
    private readonly Action<NotificationStyle> _previewNotification;
    private readonly AppSettings _workingSettings;
    private readonly bool _initialAutostart;

    private ComboBox _comboLanguage = null!;
    private CheckBox _checkAutostart = null!;
    private ComboBox _comboNotification = null!;
    private Button _buttonTestNotification = null!;

    private CheckBox _checkManageDirectMode = null!;
    private CheckBox _checkHeadphonesDirect = null!;
    private CheckBox _checkSpeakersDirect = null!;

    private CheckBox _checkEnableHotKey = null!;
    private HotKeyTextBox _hotKeyBox = null!;

    private ComboBox _comboDevice = null!;
    private Button _buttonRefreshDevices = null!;
    private TextBox _textSbPath = null!;
    private Button _buttonBrowseSbPath = null!;
    private Label _labelDllStatus = null!;
    private Button _buttonRegisterDll = null!;

    public AppSettings ResultSettings => _workingSettings;
    public bool ResultAutostart => _checkAutostart.Checked;

    public SettingsForm(
        AppSettings currentSettings,
        SoundBlasterService sbService,
        Action<NotificationStyle> previewNotification)
    {
        _workingSettings = currentSettings.Clone();
        _sbService = sbService;
        _previewNotification = previewNotification;
        _initialAutostart = AutostartService.IsEnabled();

        InitializeLayout();
        LoadValues();
    }

    private void InitializeLayout()
    {
        Text = Strings.SettingsTitle;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(564, 592);
        Padding = new Padding(12);

        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch
        {
            // Ignore icon extraction failure.
        }

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            AutoSize = false
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // General
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Direct Mode
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Hotkey
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Device & SB Path
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // Buttons bottom-aligned

        root.Controls.Add(BuildGeneralGroup(), 0, 0);
        root.Controls.Add(BuildDirectModeGroup(), 0, 1);
        root.Controls.Add(BuildHotKeyGroup(), 0, 2);
        root.Controls.Add(BuildDeviceGroup(), 0, 3);
        root.Controls.Add(BuildButtonsRow(), 0, 4);

        Controls.Add(root);
    }

    private GroupBox BuildGeneralGroup()
    {
        var group = new GroupBox
        {
            Text = Strings.GroupGeneral,
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(10, 8, 10, 10),
            Margin = new Padding(0, 0, 0, 8)
        };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 3,
            AutoSize = true
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelColumnWidth));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        grid.Controls.Add(new Label
        {
            Text = Strings.LabelLanguage,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 8, 6)
        }, 0, 0);

        _comboLanguage = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 3, 0, 6)
        };
        _comboLanguage.Items.AddRange(new object[]
        {
            Strings.LanguageAuto,
            Strings.LanguageDe,
            Strings.LanguageEn
        });
        grid.Controls.Add(_comboLanguage, 1, 0);
        grid.SetColumnSpan(_comboLanguage, 2);

        _checkAutostart = new CheckBox
        {
            Text = Strings.CheckAutostart,
            AutoSize = true,
            Margin = new Padding(0, 4, 0, 6)
        };
        grid.Controls.Add(_checkAutostart, 0, 1);
        grid.SetColumnSpan(_checkAutostart, 3);

        grid.Controls.Add(new Label
        {
            Text = Strings.LabelNotification,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 8, 2)
        }, 0, 2);

        _comboNotification = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 3, 6, 2)
        };
        _comboNotification.Items.AddRange(new object[]
        {
            Strings.NotificationOff,
            Strings.NotificationOsd,
            Strings.NotificationBalloon
        });
        _comboNotification.SelectedIndexChanged += (_, _) =>
        {
            _buttonTestNotification.Enabled = _comboNotification.SelectedIndex != (int)NotificationStyle.Off;
        };
        grid.Controls.Add(_comboNotification, 1, 2);

        _buttonTestNotification = new Button
        {
            Text = Strings.ButtonTest,
            AutoSize = true,
            MinimumSize = new Size(64, 0),
            Margin = new Padding(0, 2, 0, 2)
        };
        _buttonTestNotification.Click += (_, _) =>
        {
            var style = (NotificationStyle)Math.Max(0, _comboNotification.SelectedIndex);
            _previewNotification(style);
        };
        grid.Controls.Add(_buttonTestNotification, 2, 2);

        group.Controls.Add(grid);
        return group;
    }

    private GroupBox BuildDirectModeGroup()
    {
        var group = new GroupBox
        {
            Text = Strings.GroupDirectMode,
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(10, 8, 10, 10),
            Margin = new Padding(0, 0, 0, 8)
        };

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true
        };

        _checkManageDirectMode = new CheckBox
        {
            Text = Strings.CheckManageDirectMode,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 4)
        };
        _checkHeadphonesDirect = new CheckBox
        {
            Text = Strings.CheckHeadphonesDirect,
            AutoSize = true,
            Margin = new Padding(20, 2, 0, 2)
        };
        _checkSpeakersDirect = new CheckBox
        {
            Text = Strings.CheckSpeakersDirect,
            AutoSize = true,
            Margin = new Padding(20, 2, 0, 0)
        };

        _checkManageDirectMode.CheckedChanged += (_, _) => UpdateEnabledStates();

        panel.Controls.Add(_checkManageDirectMode);
        panel.Controls.Add(_checkHeadphonesDirect);
        panel.Controls.Add(_checkSpeakersDirect);

        group.Controls.Add(panel);
        return group;
    }

    private GroupBox BuildHotKeyGroup()
    {
        var group = new GroupBox
        {
            Text = Strings.GroupHotKey,
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(10, 8, 10, 10),
            Margin = new Padding(0, 0, 0, 8)
        };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            AutoSize = true
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelColumnWidth));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        _checkEnableHotKey = new CheckBox
        {
            Text = Strings.CheckEnableHotKey,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 6)
        };
        _checkEnableHotKey.CheckedChanged += (_, _) => UpdateEnabledStates();
        grid.Controls.Add(_checkEnableHotKey, 0, 0);
        grid.SetColumnSpan(_checkEnableHotKey, 2);

        grid.Controls.Add(new Label
        {
            Text = Strings.LabelHotKey,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 4, 8, 0)
        }, 0, 1);

        _hotKeyBox = new HotKeyTextBox
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 1, 0, 0)
        };
        grid.Controls.Add(_hotKeyBox, 1, 1);

        var hint = new Label
        {
            Text = Strings.HotKeyPlaceholder,
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Font = new Font(Font.FontFamily, 8f),
            Margin = new Padding(0, 4, 0, 4)
        };
        grid.RowCount = 3;
        grid.Controls.Add(hint, 1, 2);

        group.Controls.Add(grid);
        return group;
    }

    private GroupBox BuildDeviceGroup()
    {
        var group = new GroupBox
        {
            Text = Strings.GroupDevice,
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(10, 8, 10, 10),
            Margin = new Padding(0, 0, 0, 8)
        };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 3,
            AutoSize = true
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelColumnWidth));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        // Row 0: Device selector
        grid.Controls.Add(new Label
        {
            Text = Strings.LabelDevice,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 8, 6)
        }, 0, 0);

        _comboDevice = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 3, 6, 6)
        };
        grid.Controls.Add(_comboDevice, 1, 0);

        _buttonRefreshDevices = new Button
        {
            Text = Strings.ButtonRefresh,
            AutoSize = true,
            Margin = new Padding(0, 2, 0, 6)
        };
        _buttonRefreshDevices.Click += ButtonRefreshDevices_Click;
        grid.Controls.Add(_buttonRefreshDevices, 2, 0);

        // Row 1: SB Command path
        grid.Controls.Add(new Label
        {
            Text = Strings.LabelSbPath,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 8, 6)
        }, 0, 1);

        _textSbPath = new TextBox
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 3, 6, 6)
        };
        _textSbPath.TextChanged += (_, _) => UpdateDllStatus();
        grid.Controls.Add(_textSbPath, 1, 1);

        _buttonBrowseSbPath = new Button
        {
            Text = Strings.ButtonBrowse,
            AutoSize = true,
            Margin = new Padding(0, 2, 0, 6)
        };
        _buttonBrowseSbPath.Click += ButtonBrowseSbPath_Click;
        grid.Controls.Add(_buttonBrowseSbPath, 2, 1);

        // Row 2: DLL status + optional Register button
        _labelDllStatus = new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 4, 8, 0)
        };
        grid.Controls.Add(_labelDllStatus, 0, 2);
        grid.SetColumnSpan(_labelDllStatus, 2);

        _buttonRegisterDll = new Button
        {
            Text = Strings.ButtonRegisterDll,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 0),
            Visible = false
        };
        _buttonRegisterDll.Click += ButtonRegisterDll_Click;
        grid.Controls.Add(_buttonRegisterDll, 2, 2);

        group.Controls.Add(grid);
        return group;
    }

    private FlowLayoutPanel BuildButtonsRow()
    {
        var row = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Margin = new Padding(0, 8, 0, 0)
        };

        var buttonCancel = new Button
        {
            Text = Strings.ButtonCancel,
            DialogResult = DialogResult.Cancel,
            AutoSize = true,
            MinimumSize = new Size(92, 28),
            Margin = new Padding(6, 0, 0, 0)
        };

        var buttonSave = new Button
        {
            Text = Strings.ButtonSave,
            AutoSize = true,
            MinimumSize = new Size(92, 28),
            Margin = new Padding(0)
        };
        buttonSave.Click += ButtonSave_Click;

        AcceptButton = buttonSave;
        CancelButton = buttonCancel;

        row.Controls.Add(buttonCancel);
        row.Controls.Add(buttonSave);
        return row;
    }

    private void LoadValues()
    {
        _comboLanguage.SelectedIndex = (int)_workingSettings.Language;
        _checkAutostart.Checked = _initialAutostart;
        _comboNotification.SelectedIndex = (int)_workingSettings.NotificationStyle;
        _buttonTestNotification.Enabled = _workingSettings.NotificationStyle != NotificationStyle.Off;

        _checkManageDirectMode.Checked = _workingSettings.ManageDirectMode;
        _checkHeadphonesDirect.Checked = _workingSettings.HeadphonesDirectMode;
        _checkSpeakersDirect.Checked = _workingSettings.SpeakersDirectMode;

        _checkEnableHotKey.Checked = _workingSettings.HotKeyEnabled;
        _hotKeyBox.SetHotKey(_workingSettings.HotKeyModifiers, (Keys)_workingSettings.HotKeyKey);

        _textSbPath.Text = _workingSettings.SoundBlasterDirectory;
        PopulateDevices();
        UpdateDllStatus();
        UpdateEnabledStates();
    }

    private void PopulateDevices()
    {
        _comboDevice.Items.Clear();

        foreach (SoundBlasterDevice dev in _sbService.Devices)
        {
            _comboDevice.Items.Add(dev.DeviceName);
        }

        if (_comboDevice.Items.Count > 0)
        {
            string preferred = !string.IsNullOrWhiteSpace(_sbService.ActiveDevice?.DeviceName)
                ? _sbService.ActiveDevice!.DeviceName
                : _workingSettings.LastDeviceName;

            int idx = _comboDevice.Items.Cast<string>()
                .ToList()
                .FindIndex(name => string.Equals(name, preferred, StringComparison.OrdinalIgnoreCase));

            _comboDevice.SelectedIndex = idx >= 0 ? idx : 0;
        }
    }

    private void UpdateEnabledStates()
    {
        bool directEnabled = _checkManageDirectMode.Checked;
        _checkHeadphonesDirect.Enabled = directEnabled;
        _checkSpeakersDirect.Enabled = directEnabled;

        _hotKeyBox.Enabled = _checkEnableHotKey.Checked;
    }

    private void UpdateDllStatus()
    {
        string path = _textSbPath.Text.Trim();
        if (!SoundBlasterService.VerifyDirectory(path))
        {
            _labelDllStatus.Text = Strings.DllStatusMissing;
            _labelDllStatus.ForeColor = Color.Firebrick;
            _buttonRegisterDll.Visible = false;
            return;
        }

        if (SoundBlasterService.IsComDllRegistered(path))
        {
            _labelDllStatus.Text = Strings.DllStatusOk;
            _labelDllStatus.ForeColor = Color.ForestGreen;
            _buttonRegisterDll.Visible = false;
        }
        else
        {
            _labelDllStatus.Text = Strings.DllStatusNotRegistered;
            _labelDllStatus.ForeColor = Color.DarkOrange;
            _buttonRegisterDll.Visible = true;
        }
    }

    private void ButtonBrowseSbPath_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = Strings.BrowseDialogDescription,
            SelectedPath = _textSbPath.Text
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _textSbPath.Text = dialog.SelectedPath;
        }
    }

    private void ButtonRefreshDevices_Click(object? sender, EventArgs e)
    {
        try
        {
            string dir = _textSbPath.Text.Trim();
            _sbService.Initialize(dir, _comboDevice.SelectedItem as string ?? _workingSettings.LastDeviceName);
            PopulateDevices();
            UpdateDllStatus();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Strings.ErrorConnectFailed, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ButtonRegisterDll_Click(object? sender, EventArgs e)
    {
        string dir = _textSbPath.Text.Trim();
        if (SoundBlasterService.TryRegisterComDllElevated(dir, out string? error))
        {
            MessageBox.Show(this, Strings.RegisterDllSuccess, Strings.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            string msg = string.IsNullOrWhiteSpace(error) ? Strings.RegisterDllFailed : $"{Strings.RegisterDllFailed}\n\n{error}";
            MessageBox.Show(this, msg, Strings.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        UpdateDllStatus();
    }

    private void ButtonSave_Click(object? sender, EventArgs e)
    {
        _workingSettings.Language = (AppLanguage)Math.Max(0, _comboLanguage.SelectedIndex);
        _workingSettings.NotificationStyle = (NotificationStyle)Math.Max(0, _comboNotification.SelectedIndex);
        _workingSettings.ManageDirectMode = _checkManageDirectMode.Checked;
        _workingSettings.HeadphonesDirectMode = _checkHeadphonesDirect.Checked;
        _workingSettings.SpeakersDirectMode = _checkSpeakersDirect.Checked;
        _workingSettings.HotKeyEnabled = _checkEnableHotKey.Checked;
        _workingSettings.HotKeyModifiers = _hotKeyBox.Modifiers;
        _workingSettings.HotKeyKey = (int)_hotKeyBox.KeyCodeValue;
        _workingSettings.SoundBlasterDirectory = _textSbPath.Text.Trim();

        if (_comboDevice.SelectedItem is string deviceName)
        {
            _workingSettings.LastDeviceName = deviceName;
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
