using System;
using System.Runtime.InteropServices;

namespace StayAwake
{
    /// <summary>Win32 calls used to keep the PC awake and to reset the idle (lock) timer.</summary>
    public static class Native
    {
        public const uint ES_SYSTEM_REQUIRED = 0x00000001;
        public const uint ES_DISPLAY_REQUIRED = 0x00000002;
        public const uint ES_CONTINUOUS = 0x80000000;

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern uint SetThreadExecutionState(uint esFlags);

        [StructLayout(LayoutKind.Sequential)]
        struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }

        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        [StructLayout(LayoutKind.Sequential)]
        struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Sequential)]
        struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Explicit)]
        struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }

        [StructLayout(LayoutKind.Sequential)]
        struct INPUT { public uint type; public InputUnion u; }

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        const uint INPUT_KEYBOARD = 1;
        const uint KEYEVENTF_KEYUP = 0x0002;
        const ushort VK_F15 = 0x7E;

        /// <summary>Tells Windows the system (and optionally the display) is in use until changed again.</summary>
        public static bool Apply(bool keepAwake, bool keepDisplay)
        {
            uint flags = ES_CONTINUOUS;
            if (keepAwake)
            {
                flags |= ES_SYSTEM_REQUIRED;
                if (keepDisplay) flags |= ES_DISPLAY_REQUIRED;
            }
            return SetThreadExecutionState(flags) != 0;
        }

        /// <summary>Milliseconds since the last keyboard/mouse input in this session.</summary>
        public static uint IdleMilliseconds()
        {
            LASTINPUTINFO lii = new LASTINPUTINFO();
            lii.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
            if (!GetLastInputInfo(ref lii)) return 0;
            return unchecked((uint)Environment.TickCount - lii.dwTime);
        }

        /// <summary>
        /// Presses and releases F15 - a key that exists in Windows but not on normal keyboards, so apps ignore it.
        /// This resets the idle timer that drives the screen saver / auto-lock.
        /// </summary>
        public static bool SendF15()
        {
            INPUT[] inputs = new INPUT[2];
            inputs[0].type = INPUT_KEYBOARD;
            inputs[0].u.ki.wVk = VK_F15;
            inputs[1].type = INPUT_KEYBOARD;
            inputs[1].u.ki.wVk = VK_F15;
            inputs[1].u.ki.dwFlags = KEYEVENTF_KEYUP;
            return SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT))) == 2;
        }
    }
}
