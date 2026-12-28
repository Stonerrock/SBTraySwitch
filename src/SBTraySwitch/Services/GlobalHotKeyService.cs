using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SBTraySwitch.Services;

public sealed class GlobalHotKeyService : IDisposable
{
    public const uint ModAlt = 0x0001U;
    public const uint ModControl = 0x0002U;
    public const uint ModShift = 0x0004U;
    public const uint ModWin = 0x0008U;
    private const uint ModNoRepeat = 0x4000U;

    private const int WmHotKey = 0x0312;
    private const int HotKeyId = 0x5B01;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly HotKeyWindow _window;
    private bool _isRegistered;

    public event EventHandler? HotKeyPressed;

    public GlobalHotKeyService()
    {
        _window = new HotKeyWindow(this);
    }

    public bool Register(uint modifiers, Keys key)
    {
        Unregister();

        if (key == Keys.None)
        {
            return false;
        }

        uint vk = (uint)(key & Keys.KeyCode);
        if (vk == 0U)
        {
            return false;
        }

        _isRegistered = RegisterHotKey(_window.Handle, HotKeyId, modifiers | ModNoRepeat, vk);
        return _isRegistered;
    }

    public void Unregister()
    {
        if (_isRegistered && _window.Handle != IntPtr.Zero)
        {
            UnregisterHotKey(_window.Handle, HotKeyId);
            _isRegistered = false;
        }
    }

    public static string FormatHotKey(uint modifiers, Keys key)
    {
        if (key == Keys.None)
        {
            return string.Empty;
        }

        var parts = new List<string>(5);
        if ((modifiers & ModControl) != 0) parts.Add("Ctrl");
        if ((modifiers & ModAlt) != 0) parts.Add("Alt");
        if ((modifiers & ModShift) != 0) parts.Add("Shift");
        if ((modifiers & ModWin) != 0) parts.Add("Win");
        parts.Add((key & Keys.KeyCode).ToString());
        return string.Join(" + ", parts);
    }

    public static uint ExtractModifiers(Keys keysData)
    {
        uint modifiers = 0U;
        if ((keysData & Keys.Control) == Keys.Control) modifiers |= ModControl;
        if ((keysData & Keys.Alt) == Keys.Alt) modifiers |= ModAlt;
        if ((keysData & Keys.Shift) == Keys.Shift) modifiers |= ModShift;
        return modifiers;
    }

    public void Dispose()
    {
        Unregister();
        _window.DestroyHandle();
    }

    private sealed class HotKeyWindow : NativeWindow
    {
        private readonly GlobalHotKeyService _owner;

        public HotKeyWindow(GlobalHotKeyService owner)
        {
            _owner = owner;
            CreateHandle(new CreateParams());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmHotKey && m.WParam.ToInt32() == HotKeyId)
            {
                _owner.HotKeyPressed?.Invoke(_owner, EventArgs.Empty);
            }

            base.WndProc(ref m);
        }
    }
}
