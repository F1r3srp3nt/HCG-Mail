using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace HCG.Mail.App;

/// <summary>
/// HCG Mail's brand in one place, shared by the desktop and iOS apps: product name, endorsement line, accessible text for image lettering and the brand
/// assets. Views use these through <c>{x:Static app:Brand.…}</c>; nothing else spells them out. The brand typeface is
/// the <c>Hcg.Font.Brand</c> resource (Themes/Palette.axaml), so a licensed custom font can
/// replace Inter there without touching any view. Asset provenance: assets/branding/README.md.
/// </summary>
public static class Brand
{
    /// <summary>The product name: window title, title bar, taskbar, Alt+Tab, screen readers.</summary>
    public const string ProductName = "HCG Mail";

    /// <summary>The endorsement shown, smaller, under the wordmark.</summary>
    public const string Endorsement = "a Hakmi Capital Group Product";

    /// <summary>What the wordmark image says, for screen readers and tooltips (the lettering is an image).</summary>
    public const string WordmarkText = ProductName;

    /// <summary>The welcome card's heading text before the wordmark.</summary>
    public const string WelcomePrefix = "Welcome to";

    /// <summary>The welcome card's heading as read by screen readers: the text and the wordmark together.</summary>
    public const string WelcomeHeading = WelcomePrefix + " " + ProductName;

    /// <summary>
    /// Where the wordmark's letters start, as a fraction of the image width (the rest is transparent glow margin).
    /// Measured by assets/branding/make-wordmark.py; text placed under the wordmark lines up with the letters.
    /// </summary>
    public const double WordmarkLetterInset = 0.040;

    /// <summary>Width ÷ height of the wordmark image (960 × 247).</summary>
    public const double WordmarkAspectRatio = 960.0 / 247.0;

    public const string WordmarkUri = "avares://HCG.Mail.Presentation/Assets/Branding/hcg-mail-wordmark.png";

    /// <summary>The icon is an asset of the desktop app only: iOS takes its icon from the asset catalog.</summary>
    public const string AppIconUri = "avares://HCGMail/Assets/Icons/hcg-mail.png";

    private static Bitmap? _wordmark, _appIcon;

    /// <summary>The official HCG Mail wordmark (assets/branding/hcg-mail-wordmark-source.webp, cropped), with transparency.</summary>
    public static Bitmap Wordmark => _wordmark ??= Load(WordmarkUri);

    /// <summary>The HCG Mail application icon (assets/icons/hcg-mail-1024.png at 256 px). Desktop only, see <see cref="AppIconUri"/>.</summary>
    public static Bitmap AppIcon => _appIcon ??= Load(AppIconUri);

    private static Bitmap Load(string uri)
    {
        using var stream = AssetLoader.Open(new Uri(uri));
        return new Bitmap(stream);
    }
}
