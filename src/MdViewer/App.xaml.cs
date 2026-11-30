using System.IO;
using System.Windows;

namespace MdViewer;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        string? file = e.Args.FirstOrDefault(a => !a.StartsWith('-'));
        if (file != null) file = Path.GetFullPath(file);

        var window = new MainWindow(file);
        MainWindow = window;
        window.Show();
    }
}
