// Windows typing engine, ported from Auto Typer 1.2.0 (Linux) following its DEVELOPMENT.md.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

public class TypingStopped : Exception { public TypingStopped(string m) : base(m) { } }

// While typing, any real key press or mouse click stops it. Active only during typing.
// It looks only at "a key or button went down"; nothing is stored.
public class StopWatcher
{
    delegate IntPtr Proc(int code, IntPtr msg, IntPtr data);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookExW(int id, Proc p, IntPtr module, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr msg, IntPtr data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string name);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);

    readonly Proc keyProc, mouseProc;
    readonly bool[] held = new bool[256];     // keys still down from the hotkey
    IntPtr keyHook, mouseHook;
    Action onStop;

    public StopWatcher() { keyProc = Key; mouseProc = Mouse; }

    public void Start(Action stop)
    {
        End();
        onStop = stop;
        for (int i = 0; i < 256; i++) held[i] = (GetAsyncKeyState(i) & 0x8000) != 0;
        IntPtr m = GetModuleHandleW(null);
        keyHook = SetWindowsHookExW(13, keyProc, m, 0);
        mouseHook = SetWindowsHookExW(14, mouseProc, m, 0);
    }

    public void End()
    {
        if (keyHook != IntPtr.Zero) UnhookWindowsHookEx(keyHook);
        if (mouseHook != IntPtr.Zero) UnhookWindowsHookEx(mouseHook);
        keyHook = mouseHook = IntPtr.Zero;
        onStop = null;
    }

    static bool IsModifier(int vk) { return (vk >= 16 && vk <= 18) || vk == 91 || vk == 92 || (vk >= 160 && vk <= 165); }

    IntPtr Key(int code, IntPtr msg, IntPtr data)
    {
        if (code >= 0 && (Marshal.ReadInt32(data, 8) & 0x10) == 0)      // 0x10 = sent by a program, such as our own typing
        {
            int vk = Marshal.ReadInt32(data) & 0xFF;
            bool down = (int)msg == 0x100 || (int)msg == 0x104;
            if (!down) held[vk] = false;
            else if (!held[vk] && onStop != null)
            {
                onStop();
                if (!IsModifier(vk)) return (IntPtr)1;                  // the key that stops is not typed into the window
            }
        }
        return CallNextHookEx(keyHook, code, msg, data);
    }

    IntPtr Mouse(int code, IntPtr msg, IntPtr data)
    {
        int m = (int)msg;
        bool press = m == 0x201 || m == 0x204 || m == 0x207 || m == 0x20B;
        if (code >= 0 && press && (Marshal.ReadInt32(data, 12) & 1) == 0 && onStop != null) onStop();
        return CallNextHookEx(mouseHook, code, msg, data);
    }
}

public class Typer
{
    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Explicit)]
    struct UNION { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public UNION u; }

    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] p, int size);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr pid);
    [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint thread);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern short VkKeyScanExW(char c, IntPtr hkl);
    [DllImport("user32.dll")] static extern uint MapVirtualKeyExW(uint code, uint type, IntPtr hkl);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern short GetKeyState(int vk);
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);

    const uint EXTENDED = 1, KEYUP = 2, UNICODE = 4, SCANCODE = 8;
    const int VK_BACK = 8, VK_TAB = 9, VK_RETURN = 13, VK_SHIFT = 16, VK_ESCAPE = 27, VK_HOME = 36;

    public int CharDelay, Hold, ShiftDelay;
    public bool UndoAutoIndent;
    public volatile bool Stop;
    public Action<int, int> Progress;
    public int UnicodeCount;          // characters the keyboard layout does not have

    IntPtr target, hkl;
    bool shiftDown, caps;

    static void Pause(int ms) { if (ms > 0) Thread.Sleep(ms); }

    static void Send(ushort scan, uint flags)
    {
        INPUT[] i = new INPUT[1];
        i[0].type = 1;
        i[0].u.ki.scan = scan;
        i[0].u.ki.flags = flags;
        if (SendInput(1, i, Marshal.SizeOf(typeof(INPUT))) != 1)
            throw new TypingStopped("Windows blocked the key. If the target runs as Administrator, run Auto Typer as Administrator too.");
    }

    void SetShift(bool down)
    {
        if (down == shiftDown) return;
        if (!down) Pause(ShiftDelay);
        Send((ushort)MapVirtualKeyExW(VK_SHIFT, 0, hkl), SCANCODE | (down ? 0 : KEYUP));
        shiftDown = down;
        Pause(ShiftDelay);
    }

    void Tap(int vk, bool shift)
    {
        SetShift(shift);
        ushort sc = (ushort)MapVirtualKeyExW((uint)vk, 0, hkl);
        uint f = SCANCODE | (vk == VK_HOME ? EXTENDED : 0);
        Send(sc, f);
        try { Pause(Hold); } finally { Send(sc, f | KEYUP); }
        Pause(CharDelay);
    }

    // True when the layout has this character on a plain or Shift key.
    static bool Lookup(char c, IntPtr layout, out int vk, out bool shift)
    {
        short r = VkKeyScanExW(c, layout);
        vk = r & 0xFF; shift = (r & 0x100) != 0;
        return r != -1 && (r & 0x600) == 0;
    }

    void TypeChar(char c)
    {
        int vk; bool shift;
        if (c == '\n') { Tap(VK_RETURN, false); return; }
        if (c == '\t') { Tap(VK_TAB, false); return; }
        if (Lookup(c, hkl, out vk, out shift))
        {
            if (caps && char.ToLower(c) != char.ToUpper(c)) shift = !shift;
            Tap(vk, shift);
            return;
        }
        SetShift(false);
        Send(c, UNICODE); Pause(Hold); Send(c, UNICODE | KEYUP); Pause(CharDelay);
        UnicodeCount++;
    }

    static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }
    static bool ModifierHeld() { return Down(16) || Down(17) || Down(18) || Down(91) || Down(92) || Down(0x56); }   // 0x56 = V of the hotkey

    void Check()
    {
        if (Stop || Down(VK_ESCAPE)) throw new TypingStopped("Stopped by you.");
        if (GetForegroundWindow() != target)
            throw new TypingStopped("Stopped: another window came to the front.");
    }

    void ClearLine() { TypeChar(' '); Tap(VK_HOME, true); Tap(VK_BACK, false); }

    // Types into 'window' only; stops at once if it loses focus. Returns characters typed.
    public int Run(string text, IntPtr window)
    {
        target = window;
        hkl = GetKeyboardLayout(GetWindowThreadProcessId(target, IntPtr.Zero));
        caps = (GetKeyState(0x14) & 1) != 0;
        text = text.Replace("\r\n", "\n").Replace("\r", "\n");
        int vk; bool sh;
        foreach (char c in text)
            if (c > ' ' && c < 127 && !Lookup(c, hkl, out vk, out sh))
                throw new TypingStopped("The target window's keyboard is not English. Switch it to English (Win+Space) and start again.");

        DateTime limit = DateTime.Now.AddSeconds(10);
        while (ModifierHeld())
        {
            if (DateTime.Now > limit) throw new TypingStopped("Release Ctrl/Shift/Alt/Win and start again.");
            Check();
            Thread.Sleep(20);
        }

        int done = 0;
        bool lineStart = false;
        timeBeginPeriod(1);
        try
        {
            foreach (char c in text)
            {
                Check();
                if (lineStart && UndoAutoIndent)
                {
                    if (c == '\n') ClearLine(); else Tap(VK_HOME, true);
                }
                TypeChar(c);
                lineStart = c == '\n';
                done++;
                if (Progress != null) Progress(done, text.Length);
            }
            if (lineStart && UndoAutoIndent) ClearLine();
        }
        finally
        {
            try { SetShift(false); } finally { timeEndPeriod(1); }
        }
        return done;
    }
}
