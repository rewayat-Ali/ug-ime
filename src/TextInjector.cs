using System;
using System.Runtime.InteropServices;

namespace UgIME
{
    /// <summary>Types arbitrary Unicode text into whatever window has focus.</summary>
    public static class TextInjector
    {
        const uint INPUT_KEYBOARD = 1;
        const uint KEYEVENTF_KEYUP = 0x0002;
        const uint KEYEVENTF_UNICODE = 0x0004;

        [StructLayout(LayoutKind.Sequential)]
        struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        // x64 layout: DWORD type + 4 bytes padding, then the union at offset 8
        // The union is sized by its largest member (MOUSEINPUT, 32 bytes) -> TOTAL 40.
        // Getting this wrong makes SendInput fail with ERROR_INVALID_PARAMETER.
        [StructLayout(LayoutKind.Explicit, Size = 40)]
        struct INPUT
        {
            [FieldOffset(0)] public uint type;
            [FieldOffset(8)] public KEYBDINPUT ki;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        /// <summary>Sends N backspace keystrokes (VK_BACK), used to replace a typed word.</summary>
        public static void SendBackspace(int count)
        {
            if (count <= 0) return;
            INPUT[] inputs = new INPUT[count * 2];
            for (int i = 0; i < count; i++)
            {
                inputs[i * 2].type = INPUT_KEYBOARD;
                inputs[i * 2].ki.wVk = 0x08;
                inputs[i * 2 + 1].type = INPUT_KEYBOARD;
                inputs[i * 2 + 1].ki.wVk = 0x08;
                inputs[i * 2 + 1].ki.dwFlags = KEYEVENTF_KEYUP;
            }
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void Send(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            INPUT[] inputs = new INPUT[text.Length * 2];
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                inputs[i * 2].type = INPUT_KEYBOARD;
                inputs[i * 2].ki.wScan = ch;
                inputs[i * 2].ki.dwFlags = KEYEVENTF_UNICODE;

                inputs[i * 2 + 1].type = INPUT_KEYBOARD;
                inputs[i * 2 + 1].ki.wScan = ch;
                inputs[i * 2 + 1].ki.dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP;
            }

            int size = Marshal.SizeOf(typeof(INPUT));
            uint sent = SendInput((uint)inputs.Length, inputs, size);
            if (sent != inputs.Length)
                throw new InvalidOperationException("SendInput sent " + sent + "/" + inputs.Length + ", error " + Marshal.GetLastWin32Error());
        }
    }
}
