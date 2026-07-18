using Microsoft.UI.Xaml.Controls;
namespace WinClipboard.Desktop;

/// <summary>
/// Displays the intentionally small startup surface while clipboard features are
/// introduced through independently verifiable vertical slices.
/// </summary>

/// <summary>
/// The main content page displayed inside the application window.
/// </summary>
public sealed partial class MainPage : Page
{
    /// <summary>Initializes XAML bindings for the startup surface.</summary>
    public MainPage()
    {
        InitializeComponent();
    }
}
