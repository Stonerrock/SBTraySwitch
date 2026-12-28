using System.Windows.Forms;
using SBTraySwitch.Localization;
using SBTraySwitch.Services;

namespace SBTraySwitch.UI;

public sealed class HotKeyTextBox : TextBox
{
    public uint Modifiers { get; private set; }
    public Keys KeyCodeValue { get; private set; } = Keys.None;

    public HotKeyTextBox()
    {
        ReadOnly = true;
        ShortcutsEnabled = false;
        BackColor = System.Drawing.SystemColors.Window;
    }

    public void SetHotKey(uint modifiers, Keys key)
    {
        Modifiers = modifiers;
        KeyCodeValue = key & Keys.KeyCode;
        UpdateDisplay();
    }

    public void ClearHotKey()
    {
        Modifiers = 0U;
        KeyCodeValue = Keys.None;
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        Text = KeyCodeValue == Keys.None
            ? Strings.HotKeyNone
            : GlobalHotKeyService.FormatHotKey(Modifiers, KeyCodeValue);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;

        Keys key = e.KeyCode;

        if (key == Keys.Back || key == Keys.Delete || key == Keys.Escape)
        {
            ClearHotKey();
            return;
        }

        if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu ||
            key == Keys.LWin || key == Keys.RWin)
        {
            return;
        }

        uint modifiers = GlobalHotKeyService.ExtractModifiers(e.KeyData);
        SetHotKey(modifiers, key);
    }
}
