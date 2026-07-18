using Microsoft.UI.Xaml;
namespace WinClipboard.Desktop;

/// <summary>
/// 应用程序入口，以及进程范围 WinUI 窗口引用的所有者。
/// 此 UI 层类型当前只创建应用外壳；剪贴板服务将在后续垂直切片中接入，
/// 以保证核心能力演进期间启动流程仍然可靠。
/// </summary>
public partial class App : Microsoft.UI.Xaml.Application
{
    /// <summary>
    /// 获取主应用窗口。需要窗口引用的对话框、选择器和互操作代码可使用 <c>App.Window</c>。
    /// </summary>
    public static Window Window { get; private set; } = null!;

    /// <summary>
    /// 获取 UI 线程调度队列。后台回调必须通过 <c>App.DispatcherQueue</c> 切回 UI 线程。
    /// 使用完整类型名以避免与 <see cref="Windows.System.DispatcherQueue"/> 发生 CS0104 歧义。
    /// </summary>
    public static Microsoft.UI.Dispatching.DispatcherQueue DispatcherQueue { get; private set; } = null!;

    /// <summary>
    /// 获取原生窗口句柄（HWND），供文件选择器、<c>DataTransferManager</c> 和需要
    /// <c>InitializeWithWindow</c> 的 WinRT 互操作使用。
    /// </summary>
    public static nint WindowHandle =>
        WinRT.Interop.WindowNative.GetWindowHandle(Window);

    /// <summary>在创建首个窗口前初始化应用资源。</summary>
    public App()
    {
        InitializeComponent();
    }

    /// <summary>为本次启动请求创建并激活主应用窗口。</summary>
    /// <param name="args">启动请求及进程的上下文信息。</param>
    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        Window = new MainWindow();
        DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        Window.Activate();
    }
}
