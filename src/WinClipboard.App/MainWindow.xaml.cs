using Microsoft.UI.Xaml;

namespace WinClipboard.Desktop;

/// <summary>
/// 承载应用外壳的根导航 Frame 与 WinUI 标题栏。
/// 页面 UI 和交互逻辑应放在对应 Page 中，以便使用导航事件与 Loaded 生命周期。
/// </summary>
public sealed partial class MainWindow : Window
{
    /// <summary>初始化窗口外观，并导航至启动占位页。</summary>
    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        AppWindow.SetIcon("Assets/AppIcon.ico");

        // 启动时将根 Frame 导航到主页面。
        RootFrame.Navigate(typeof(MainPage));
    }
}
