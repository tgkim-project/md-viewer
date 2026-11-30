using System.IO;
using System.Text.Json;
using MdViewer.Localization;

namespace MdViewer;

public enum AppTheme { System, Light, Dark }

/// <summary>%APPDATA%\MdViewer\settings.json 에 저장되는 사용자 설정.</summary>
public sealed class AppSettings
{
    private const int MaxRecent = 10;

    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MdViewer");

    private static string FilePath => Path.Combine(Folder, "settings.json");

    public AppTheme Theme { get; set; } = AppTheme.System;
    public AppLanguage Language { get; set; } = AppLanguage.System;
    public bool TocVisible { get; set; } = true;
    public double TocWidth { get; set; } = 260;
    public bool AutoReload { get; set; } = true;
    public double Zoom { get; set; } = 1.0;
    public double WindowWidth { get; set; } = 1100;
    public double WindowHeight { get; set; } = 800;
    public bool WindowMaximized { get; set; }
    public List<string> RecentFiles { get; set; } = new();

    public void AddRecent(string path)
    {
        RecentFiles.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
        RecentFiles.Insert(0, path);
        if (RecentFiles.Count > MaxRecent) RecentFiles.RemoveRange(MaxRecent, RecentFiles.Count - MaxRecent);
    }

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch
        {
            // 손상된 설정 파일은 무시하고 기본값으로 시작한다.
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // 설정 저장 실패는 앱 동작에 영향을 주지 않는다.
        }
    }
}
