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

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern IntPtr GetKeyboardLayout(uint threadId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int ToUnicodeEx(uint vk, uint scan, byte[] keyState, [Out] StringBuilder buffer, int size, uint flags, IntPtr layout);

        private IntPtr _kbHookId = IntPtr.Zero;
        private IntPtr _mouseHookId = IntPtr.Zero;
        private readonly HookProc _kbProc;
        private readonly HookProc _mouseProc;

        private readonly Typist _typist = new Typist();

        public bool Enabled { get; set; }
        public OutputMode Mode { get { return _typist.Mode; } set { _typist.Mode = value; } }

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
            _typist.Reset();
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

                bool caps = (GetKeyState(0x14) & 0x0001) != 0;
                char mark = Mode == OutputMode.FmAbhaya ? CharFor(kb.vkCode, kb.scanCode, shift) : '\0';
                int back;
                string text;
                if (_typist.Press(key, shift, caps, mark, out back, out text))
                {
                    Send(back, text);
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(_kbHookId, nCode, wParam, lParam);
        }

        /// <summary>The character a key prints in the window being typed in, on that window's keyboard layout.</summary>
        public static char CharFor(uint vk, uint scan, bool shift)
        {
            uint pid;
            IntPtr layout = GetKeyboardLayout(GetWindowThreadProcessId(GetForegroundWindow(), out pid));
            var keys = new byte[256];
            if (shift) keys[0x10] = 0x80;
            var sb = new StringBuilder(8);
            // Flag 4 leaves the keyboard state alone, so accents typed by the user are not disturbed
            return ToUnicodeEx(vk, scan, keys, sb, sb.Capacity, 4, layout) == 1 ? sb[0] : '\0';
        }

        private static void Send(int backspaces, string text)
        {
            if (backspaces == 0 && text.Length == 0) return;
            var inputs = new List<INPUT>((backspaces + text.Length) * 2);
            for (int i = 0; i < backspaces; i++)
            {
                inputs.Add(CreateVkInput(VK_BACK, false));
                inputs.Add(CreateVkInput(VK_BACK, true));
            }
            foreach (char ch in text)
            {
                inputs.Add(CreateUnicodeInput(ch, false));
                inputs.Add(CreateUnicodeInput(ch, true));
            }
            SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(INPUT)));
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
