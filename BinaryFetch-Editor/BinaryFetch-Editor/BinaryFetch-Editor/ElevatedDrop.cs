using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

namespace BinaryFetchEditor;

/// <summary>Windows blocks normal drag and drop into apps running as administrator
/// (for example when started from an elevated Visual Studio). This uses the older
/// WM_DROPFILES message instead, which can be allowed through.</summary>
internal static class ElevatedDrop
{
    private const uint WM_DROPFILES = 0x0233, WM_COPYDATA = 0x004A, WM_COPYGLOBALDATA = 0x0049;

    private delegate bool EnumProc(IntPtr hwnd, IntPtr data);
    private delegate IntPtr SubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data);

    [DllImport("shell32.dll")] private static extern void DragAcceptFiles(IntPtr hwnd, bool accept);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "DragQueryFileW")]
    private static extern uint DragQueryFile(IntPtr drop, uint index, StringBuilder? file, uint size);
    [DllImport("shell32.dll")] private static extern void DragFinish(IntPtr drop);
    [DllImport("user32.dll")] private static extern bool ChangeWindowMessageFilterEx(IntPtr hwnd, uint message, uint action, IntPtr info);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr parent, EnumProc proc, IntPtr data);
    [DllImport("ole32.dll")] private static extern int RevokeDragDrop(IntPtr hwnd);
    [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(IntPtr hwnd, SubclassProc proc, UIntPtr id, UIntPtr data);
    [DllImport("comctl32.dll")] private static extern IntPtr DefSubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    private static SubclassProc? _proc;   // must stay alive while the window exists
    private static Action<string>? _onFile;

    public static bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static void Enable(IntPtr window, Action<string> onFile)
    {
        _onFile = onFile;
        _proc = Handle;
        var handles = new List<IntPtr> { window };
        EnumChildWindows(window, (h, _) => { handles.Add(h); return true; }, IntPtr.Zero);
        foreach (var h in handles)
        {
            RevokeDragDrop(h);
            foreach (var m in new[] { WM_DROPFILES, WM_COPYDATA, WM_COPYGLOBALDATA })
                ChangeWindowMessageFilterEx(h, m, 1, IntPtr.Zero);
            DragAcceptFiles(h, true);
            SetWindowSubclass(h, _proc, (UIntPtr)1, UIntPtr.Zero);
        }
    }

    private static IntPtr Handle(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data)
    {
        if (message != WM_DROPFILES) return DefSubclassProc(hwnd, message, wParam, lParam);
        var length = DragQueryFile(wParam, 0, null, 0);
        var path = new StringBuilder((int)length + 1);
        DragQueryFile(wParam, 0, path, length + 1);
        DragFinish(wParam);
        if (length > 0) _onFile?.Invoke(path.ToString());
        return IntPtr.Zero;
    }
}
