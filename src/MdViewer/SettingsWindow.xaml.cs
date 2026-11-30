using System.Windows;
using System.Windows.Controls;
using MdViewer.Localization;

namespace MdViewer;

/// <summary>언어·테마·문서·Windows 연결 설정. 바꾸는 즉시 메인 창에 적용되고 저장된다.</summary>
public partial class SettingsWindow : Window
{
    private readonly MainWindow _main;
    private bool _loading;

    public SettingsWindow(MainWindow main)
    {
        _main = main;
        Owner = main;
        InitializeComponent();
        LoadValues();

        // 언어가 바뀌면 콤보박스의 선택 표시와 상태 문구를 새 언어로 다시 그린다.
        EventHandler onLanguage = (_, _) => LoadValues();
        Loc.Instance.LanguageChanged += onLanguage;
        Closed += (_, _) => Loc.Instance.LanguageChanged -= onLanguage;
        Loaded += (_, _) => LanguageCombo.Focus();
    }

    private void LoadValues()
    {
        _loading = true;
        var s = _main.Settings;
        Select(LanguageCombo, s.Language.ToString());
        Select(ThemeCombo, s.Theme.ToString());
        TocCheck.IsChecked = s.TocVisible;
        AutoReloadCheck.IsChecked = s.AutoReload;
        UpdateAssociation();
        _loading = false;
    }

    /// <summary>
    /// 같은 항목을 다시 선택해도 닫힌 콤보박스의 표시 문구는 갱신되지 않으므로, 선택을 비웠다가 다시 고른다.
    /// </summary>
    private static void Select(ComboBox combo, string tag)
    {
        combo.SelectedIndex = -1;
        combo.SelectedItem = combo.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == tag)
                             ?? combo.Items[0];
    }

    private static string? SelectedTag(ComboBox combo) => (combo.SelectedItem as ComboBoxItem)?.Tag as string;

    private void UpdateAssociation()
    {
        bool registered = FileAssociation.IsRegistered();
        AssocStatus.Text = Loc.T(registered ? "Settings_Assoc_On" : "Settings_Assoc_Off");
        UnassocButton.IsEnabled = registered;
    }

    private void LanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || !Enum.TryParse(SelectedTag(LanguageCombo), out AppLanguage lang)) return;
        if (lang != _main.Settings.Language) _main.SetLanguage(lang);
    }

    private void ThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || !Enum.TryParse(SelectedTag(ThemeCombo), out AppTheme theme)) return;
        if (theme != _main.Settings.Theme) _main.SetTheme(theme);
    }

    private void TocCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loading) _main.SetTocVisible(TocCheck.IsChecked == true);
    }

    private void AutoReloadCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loading) _main.SetAutoReload(AutoReloadCheck.IsChecked == true);
    }

    private void AssocButton_Click(object sender, RoutedEventArgs e)
    {
        _main.SetFileAssociation(true, this);
        UpdateAssociation();
    }

    private void UnassocButton_Click(object sender, RoutedEventArgs e)
    {
        _main.SetFileAssociation(false, this);
        UpdateAssociation();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
