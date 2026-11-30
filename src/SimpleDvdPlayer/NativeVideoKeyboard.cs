using System.Runtime.InteropServices;

namespace SimpleDvdPlayer;

internal sealed class NativeVideoKeyboard : IDisposable
{
    private readonly Control _owner;
    private readonly Control _video;
    private IntPtr _ownerHandle;
    private readonly uint _uiThread;
    private readonly Func<Keys, bool> _dispatch;
    private readonly KeyboardHook _callback;
    private readonly List<IntPtr> _hooks = [];
    private HashSet<IntPtr> _nativeWindows = [];
    private volatile bool _inMenu;
    private volatile bool _fullscreen;
    private volatile bool _disposed;

    public NativeVideoKeyboard(Control owner, Control video, Func<Keys, bool> dispatch)
    {
        _owner = owner;
        _video = video;
        _ownerHandle = owner.Handle;
        _uiThread = GetCurrentThreadId();
        _dispatch = dispatch;
        _callback = OnKeyboard;
    }

    public void Refresh(bool inMenu, bool fullscreen)
    {
        if (_owner.IsHandleCreated) { _ownerHandle = _owner.Handle; }
        _inMenu = inMenu;
        _fullscreen = fullscreen;
        if (_disposed || !_video.IsHandleCreated) { return; }
        var windows = new HashSet<IntPtr>();
        var threads = new HashSet<uint>();
        EnumChildWindows(_video.Handle, (window, _) =>
        {
            var thread = GetWindowThreadProcessId(window, out var process);
            if (thread != _uiThread && process == (uint)Environment.ProcessId)
            {
                windows.Add(window);
                threads.Add(thread);
            }
            return true;
        }, IntPtr.Zero);
        if (_nativeWindows.SetEquals(windows)) { return; }
        ReleaseHooks();
        _nativeWindows = windows;
        foreach (var thread in threads)
        {
            var hook = SetWindowsHookEx(2, _callback, IntPtr.Zero, thread);
            if (hook != IntPtr.Zero) { _hooks.Add(hook); }
            else { AppLog.Write($"Native video keyboard hook failed: {Marshal.GetLastWin32Error()}"); }
        }
    }

    private IntPtr OnKeyboard(int code, IntPtr virtualKey, IntPtr flags)
    {
        var key = (Keys)virtualKey.ToInt32();
        var supported = key is Keys.Space or Keys.F11 || (key == Keys.Escape && _fullscreen) ||
            (_inMenu && key is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Enter);
        if (code == 0 && !_disposed && supported && GetForegroundWindow() == _ownerHandle &&
            (GetKeyState(0x10) & 0x8000) == 0 && (GetKeyState(0x11) & 0x8000) == 0 &&
            (GetKeyState(0x12) & 0x8000) == 0)
        {
            var bits = flags.ToInt64();
            var released = (bits & (1L << 31)) != 0;
            var repeated = (bits & (1L << 30)) != 0;
            if (!released && (!repeated || key is Keys.Up or Keys.Down or Keys.Left or Keys.Right))
            {
                try { _owner.BeginInvoke(() => { if (!_disposed) { _dispatch(key); } }); }
                catch (InvalidOperationException) { }
            }
            return new IntPtr(1);
        }
        return CallNextHookEx(IntPtr.Zero, code, virtualKey, flags);
    }

    private void ReleaseHooks()
    {
        foreach (var hook in _hooks) { UnhookWindowsHookEx(hook); }
        _hooks.Clear();
    }

    internal static bool IsPlayerActive(Form owner)
    {
        var foreground = GetForegroundWindow();
        return foreground == owner.Handle || owner.OwnedForms.Any(form => form.IsHandleCreated && form.Handle == foreground);
    }

    public void Dispose()
    {
        _disposed = true;
        ReleaseHooks();
        GC.KeepAlive(_callback);
    }

    private delegate IntPtr KeyboardHook(int code, IntPtr virtualKey, IntPtr flags);
    private delegate bool EnumWindow(IntPtr window, IntPtr parameter);

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int type, KeyboardHook callback, IntPtr module, uint thread);
    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr virtualKey, IntPtr flags);
    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr parent, EnumWindow callback, IntPtr parameter);
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern short GetKeyState(int key);
}