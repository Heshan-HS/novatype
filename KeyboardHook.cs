using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace NovaType
{
    public class KeyboardHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WH_MOUSE_LL = 14;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_UNICODE = 0x0004;
        private const ushort VK_BACK = 0x08;
        private static readonly IntPtr INJECT_TAG = new IntPtr(0x4E545950); // "NTYP"

        private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public INPUTUNION U;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct INPUTUNION
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx, dy;
            public uint mouseData, dwFlags, time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL, wParamH;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int nVirtKey);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private IntPtr _kbHookId = IntPtr.Zero;
        private IntPtr _mouseHookId = IntPtr.Zero;
        private readonly HookProc _kbProc;
        private readonly HookProc _mouseProc;

        private readonly StringBuilder _buffer = new StringBuilder();
        private string _lastOutput = string.Empty;

        public bool Enabled { get; set; }
        public OutputMode Mode { get; set; }

        public event Action StateChanged;

        public KeyboardHook()
        {
            _kbProc = KbHookCallback;
            _mouseProc = MouseHookCallback;
            Enabled = false;
            Mode = OutputMode.Unicode;
        }

        public void Start()
        {
            if (_kbHookId != IntPtr.Zero) return;
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                IntPtr hMod = GetModuleHandle(curModule.ModuleName);
                _kbHookId = SetWindowsHookEx(WH_KEYBOARD_LL, _kbProc, hMod, 0);
                _mouseHookId = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, hMod, 0);
            }
        }

        public void ResetBuffer()
        {
            _buffer.Clear();
            _lastOutput = string.Empty;
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == WM_LBUTTONDOWN || msg == WM_RBUTTONDOWN)
                {
                    ResetBuffer();
                }
            }
            return CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
        }

        private static bool IsDown(int vk)
        {
            return (GetAsyncKeyState(vk) & 0x8000) != 0;
        }

        private IntPtr KbHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
            {
                KBDLLHOOKSTRUCT kb = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));

                // Never process our own injected keystrokes!
                if (kb.dwExtraInfo == INJECT_TAG)
                    return CallNextHookEx(_kbHookId, nCode, wParam, lParam);

                bool ctrl = IsDown(0x11);  // VK_CONTROL
                bool shift = IsDown(0x10); // VK_SHIFT
                bool alt = IsDown(0x12);   // VK_MENU
                bool win = IsDown(0x5B) || IsDown(0x5C);

                // Global Hotkey: Ctrl + Shift + S => Toggle ON/OFF
                if (ctrl && shift && !alt && !win && kb.vkCode == (uint)Keys.S)
                {
                    Enabled = !Enabled;
                    ResetBuffer();
                    if (StateChanged != null) StateChanged();
                    return (IntPtr)1; // swallow keystroke
                }

                // Global Hotkey: Ctrl + Shift + U => Switch UNICODE / FM Abhaya
                if (ctrl && shift && !alt && !win && kb.vkCode == (uint)Keys.U)
                {
                    Mode = (Mode == OutputMode.Unicode) ? OutputMode.FmAbhaya : OutputMode.Unicode;
                    ResetBuffer();
                    if (StateChanged != null) StateChanged();
                    return (IntPtr)1;
                }

                if (!Enabled)
                    return CallNextHookEx(_kbHookId, nCode, wParam, lParam);

                // Shortcuts / navigation reset current word buffer
                if (ctrl || alt || win)
                {
                    ResetBuffer();
                    return CallNextHookEx(_kbHookId, nCode, wParam, lParam);
                }

                Keys key = (Keys)kb.vkCode;

                // Handle Backspace inside active word
                if (key == Keys.Back)
                {
                    if (_buffer.Length > 0)
                    {
                        _buffer.Length -= 1;
                        ApplyReplacement(SinglishEngine.Convert(_buffer.ToString(), Mode));
                        return (IntPtr)1;
                    }
                    return CallNextHookEx(_kbHookId, nCode, wParam, lParam);
                }

                // Letters A-Z plus UCSC vowel modifier keys: backslash (\) and apostrophe (')
                if ((key >= Keys.A && key <= Keys.Z) || (!shift && (key == Keys.Oem5 || key == Keys.OemQuotes)))
                {
                    char ch;
                    if (key == Keys.Oem5)
                    {
                        ch = '\\';
                    }
                    else if (key == Keys.OemQuotes)
                    {
                        ch = '\'';
                    }
                    else
                    {
                        bool caps = (GetKeyState(0x14) & 0x0001) != 0;
                        bool upper = shift ^ caps;
                        ch = (char)((upper ? 'A' : 'a') + (key - Keys.A));
                    }
                    _buffer.Append(ch);
                    ApplyReplacement(SinglishEngine.Convert(_buffer.ToString(), Mode));
                    return (IntPtr)1;
                }

                // Boundary keys reset buffer and pass through
                if (key == Keys.Space || key == Keys.Return || key == Keys.Tab ||
                    key == Keys.Escape || key == Keys.Left || key == Keys.Right ||
                    key == Keys.Up || key == Keys.Down || key == Keys.Home ||
                    key == Keys.End || key == Keys.PageUp || key == Keys.PageDown ||
                    key == Keys.Delete || key == Keys.OemPeriod || key == Keys.Oemcomma ||
                    key == Keys.OemQuestion || key == Keys.OemSemicolon ||
                    (key >= Keys.D0 && key <= Keys.D9))
                {
                    ResetBuffer();
                    return CallNextHookEx(_kbHookId, nCode, wParam, lParam);
                }
            }
            return CallNextHookEx(_kbHookId, nCode, wParam, lParam);
        }

        private void ApplyReplacement(string newOutput)
        {
            string oldOut = _lastOutput ?? string.Empty;
            int prefixLen = 0;
            int maxPref = Math.Min(oldOut.Length, newOutput.Length);
            while (prefixLen < maxPref && oldOut[prefixLen] == newOutput[prefixLen])
            {
                prefixLen++;
            }

            // Avoid splitting a UTF-16 surrogate pair or ZWJ sequence mid-way
            int backspaces = oldOut.Length - prefixLen;
            string toType = newOutput.Substring(prefixLen);

            if (backspaces == 0 && toType.Length == 0)
                return;

            var inputs = new List<INPUT>(backspaces * 2 + toType.Length * 2);

            for (int i = 0; i < backspaces; i++)
            {
                inputs.Add(CreateVkInput(VK_BACK, false));
                inputs.Add(CreateVkInput(VK_BACK, true));
            }

            foreach (char ch in toType)
            {
                inputs.Add(CreateUnicodeInput(ch, false));
                inputs.Add(CreateUnicodeInput(ch, true));
            }

            if (inputs.Count > 0)
            {
                SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(INPUT)));
            }

            _lastOutput = newOutput;
        }

        private static INPUT CreateVkInput(ushort vk, bool keyUp)
        {
            INPUT inp = new INPUT();
            inp.type = INPUT_KEYBOARD;
            inp.U.ki.wVk = vk;
            inp.U.ki.wScan = 0;
            inp.U.ki.dwFlags = keyUp ? KEYEVENTF_KEYUP : 0;
            inp.U.ki.dwExtraInfo = INJECT_TAG;
            return inp;
        }

        private static INPUT CreateUnicodeInput(char ch, bool keyUp)
        {
            INPUT inp = new INPUT();
            inp.type = INPUT_KEYBOARD;
            inp.U.ki.wVk = 0;
            inp.U.ki.wScan = ch;
            inp.U.ki.dwFlags = KEYEVENTF_UNICODE | (keyUp ? KEYEVENTF_KEYUP : 0);
            inp.U.ki.dwExtraInfo = INJECT_TAG;
            return inp;
        }

        public void Dispose()
        {
            if (_kbHookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_kbHookId);
                _kbHookId = IntPtr.Zero;
            }
            if (_mouseHookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_mouseHookId);
                _mouseHookId = IntPtr.Zero;
            }
        }
    }
}
