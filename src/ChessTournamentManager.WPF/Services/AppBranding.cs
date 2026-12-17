using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ChessTournamentManager.WPF.Services;

/// <summary>
/// Name, tagline and logo of the application. The logo is read from Assets/swissgrid.png
/// (and the window icon from Assets/swissgrid.ico). If a file is missing, the program still
/// runs and shows a chess-knight sign instead.
/// </summary>
public static class AppBranding
{
    public const string Name = "SwissGrid";

    /// <summary>Who made the program, shown small at the bottom of the menu.</summary>
    public const string CreditTitle = "Lebanese University";

    public const string CreditSubtitle = "Made by Faculty of Engineering students";

    public const string Tagline = "Chess tournament manager";

    public static string Version
    {
        get
        {
            Version? version = Assembly.GetExecutingAssembly().GetName().Version;
            return version == null ? string.Empty : $"Version {version.Major}.{version.Minor}";
        }
    }

    public static ImageSource? Logo { get; } = TryLoad("Assets/swissgrid.png");

    public static ImageSource? WindowIcon { get; } = TryLoad("Assets/swissgrid.ico") ?? Logo;

    public static bool HasLogo => Logo != null;

    public static bool HasNoLogo => Logo == null;

    private static ImageSource? TryLoad(string path)
    {
        try
        {
            var uri = new Uri($"pack://application:,,,/{path}", UriKind.Absolute);
            if (Application.GetResourceStream(uri) == null)
            {
                return null;
            }

            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = uri;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or InvalidOperationException)
        {
            return null; // resource not included in this build
        }
    }
}
