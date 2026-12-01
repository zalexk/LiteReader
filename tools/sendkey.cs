using System;
using System.Runtime.InteropServices;

// 开发期探针：用 SendInput 注入一次系统级按键，验证 WH_KEYBOARD_LL 钩子能否收到事件。
internal static class SendKey
{
    private const uint INPUT_KEYBOARD = 1;
    private const ushort VK_DOWN = 0x28;
    private const ushort VK_UP = 0x26;

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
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
        public ushort wParamL;
        public ushort wParamH;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion u;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    private static int Main(string[] args)
    {
        ushort vk = VK_DOWN;
        int count = 1;
        if (args.Length > 0 && args[0] == "up") vk = VK_UP;
        if (args.Length > 1) int.TryParse(args[1], out count);
        if (count < 1) count = 1;

        INPUT[] inputs = new INPUT[count * 2];
        for (int i = 0; i < count; i++)
        {
            inputs[i * 2] = MakeKey(vk, false);
            inputs[i * 2 + 1] = MakeKey(vk, true);
        }

        int size = Marshal.SizeOf(typeof(INPUT));
        uint sent = SendInput((uint)inputs.Length, inputs, size);
        Console.WriteLine("SendInput size=" + size + " sent=" + sent + "/" + inputs.Length
            + " lastError=" + Marshal.GetLastWin32Error());
        return sent == inputs.Length ? 0 : 1;
    }

    private static INPUT MakeKey(ushort vk, bool up)
    {
        INPUT input = new INPUT();
        input.type = INPUT_KEYBOARD;
        input.u.ki = new KEYBDINPUT();
        input.u.ki.wVk = vk;
        input.u.ki.wScan = 0;
        input.u.ki.dwFlags = up ? 0x0002u : 0u;
        return input;
    }
}
