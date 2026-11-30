using System.Runtime.InteropServices;
using MdViewer.Localization;
using Microsoft.Win32;

namespace MdViewer;

/// <summary>
/// 현재 사용자(HKCU) 범위에서 .md/.markdown 파일의 "연결 프로그램" 목록에 MD Viewer를 등록한다.
/// 관리자 권한이 필요 없고, 기본 앱 지정은 Windows 설정에서 사용자가 직접 선택한다.
/// </summary>
public static class FileAssociation
{
    private const string ProgId = "MdViewer.Markdown";
    private static readonly string[] Extensions = { ".md", ".markdown", ".mdown", ".mkd" };

    public static void Register()
    {
        string exe = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot determine the executable path.");

        using (var prog = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}"))
        {
            prog.SetValue("", Loc.T("Assoc_TypeName"));
            using (var icon = prog.CreateSubKey("DefaultIcon")) icon.SetValue("", $"\"{exe}\",0");
            using (var cmd = prog.CreateSubKey(@"shell\open\command")) cmd.SetValue("", $"\"{exe}\" \"%1\"");
        }

        foreach (string ext in Extensions)
        {
            using var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ext}\OpenWithProgids");
            key.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
        }

        using (var app = Registry.CurrentUser.CreateSubKey(@"Software\Classes\Applications\MdViewer.exe"))
        {
            app.SetValue("FriendlyAppName", "MD Viewer");
            using (var cmd = app.CreateSubKey(@"shell\open\command")) cmd.SetValue("", $"\"{exe}\" \"%1\"");
            using (var types = app.CreateSubKey("SupportedTypes"))
                foreach (string ext in Extensions) types.SetValue(ext, "");
        }

        NotifyShell();
    }

    public static void Unregister()
    {
        Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{ProgId}", false);
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\Applications\MdViewer.exe", false);
        foreach (string ext in Extensions)
        {
            using var key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ext}\OpenWithProgids", writable: true);
            key?.DeleteValue(ProgId, false);
        }
        NotifyShell();
    }

    public static bool IsRegistered()
    {
        using var key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ProgId}\shell\open\command");
        return key?.GetValue("") is string cmd
               && Environment.ProcessPath is string exe
               && cmd.Contains(exe, StringComparison.OrdinalIgnoreCase);
    }

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

    private static void NotifyShell() => SHChangeNotify(0x08000000 /* SHCNE_ASSOCCHANGED */, 0, IntPtr.Zero, IntPtr.Zero);
}
