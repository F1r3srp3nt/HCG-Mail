using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using HCG.Mail.App;
using HCG.Mail.App.Services;
using HCG.Mail.App.Views;
using HCG.Mail.Core.Settings;
using HCG.Mail.Mobile.Views;
using Microsoft.Extensions.DependencyInjection;

namespace HCG.Mail.Mobile.Tests;

/// <summary>
/// The official HCG Mail wordmark on iPhone and iPad: the shared asset (<see cref="Brand"/>), in proportion and inside
/// the screen in both themes, at every supported width and at large text sizes, with one spoken name.
/// </summary>
public sealed class BrandingTests
{
    [AvaloniaTheory]
    [InlineData(ThemeKind.HcgFuture, 390, 844, 1.0, "iphone-dark")]
    [InlineData(ThemeKind.HcgClassic, 390, 844, 1.0, "iphone-light")]
    [InlineData(ThemeKind.HcgFuture, 375, 667, 1.6, "se-large-text-dark")]
    [InlineData(ThemeKind.HcgClassic, 320, 1180, 1.6, "split-large-text-light")]
    [InlineData(ThemeKind.HcgFuture, 844, 390, 1.0, "iphone-landscape-dark")]
    [InlineData(ThemeKind.HcgFuture, 820, 1180, 1.0, "ipad-dark")]
    [InlineData(ThemeKind.HcgClassic, 1180, 820, 1.0, "ipad-landscape-light")]
    public async Task Welcome_shows_the_wordmark_in_proportion(ThemeKind theme, double w, double h, double textScale, string name)
    {
        await using var ui = await MobileHarness.StartAsync((w, h), new FakeMobilePlatform { TextScale = textScale }, realMode: true);
        ui.Services.GetRequiredService<ThemeService>().SetTheme(theme);
        await MobileHarness.Settle();
        Assert.True(ui.Mail.ShowWelcome, "a new user (no account) sees the welcome screen");
        ui.Capture("welcome-" + name);

        var welcome = ui.View.Welcome;
        var heading = welcome.FindControl<WrapPanel>("WelcomeHeading")!;
        var prefix = welcome.FindControl<TextBlock>("WelcomePrefix")!;
        var wordmark = welcome.FindControl<Image>("WelcomeWordmark")!;
        Assert.Same(Brand.Wordmark, wordmark.Source);
        Assert.Equal("Welcome to", prefix.Text);
        Assert.True(prefix.TextLayout.Width <= prefix.Bounds.Width + 0.5, "the heading text wraps instead of being cut off");
        AssertInProportionAndOnScreen(wordmark, ui.Window, minimumWidth: 160);

        // One spoken heading; its parts are hidden from VoiceOver, and the name is not also written as text.
        Assert.Equal("Welcome to HCG Mail", AutomationProperties.GetName(heading));
        Assert.Equal(1, AutomationProperties.GetHeadingLevel(heading));
        Assert.Equal(AccessibilityView.Raw, AutomationProperties.GetAccessibilityView(prefix));
        Assert.Equal(AccessibilityView.Raw, AutomationProperties.GetAccessibilityView(wordmark));
        var texts = welcome.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text ?? "").ToList();
        Assert.DoesNotContain(texts, t => t.Contains("HCG Mail", StringComparison.OrdinalIgnoreCase));
        Assert.Single(texts, Brand.Endorsement);
        Assert.Single(welcome.GetVisualDescendants().OfType<Image>()); // no generic HCG logo beside it
    }

    [AvaloniaTheory]
    [InlineData(ThemeKind.HcgFuture, 390, 844, 1.0, "iphone-dark")]
    [InlineData(ThemeKind.HcgClassic, 390, 844, 1.0, "iphone-light")]
    [InlineData(ThemeKind.HcgFuture, 375, 667, 1.6, "se-large-text-dark")]
    [InlineData(ThemeKind.HcgClassic, 1180, 820, 1.0, "ipad-landscape-light")]
    public async Task Mailboxes_and_About_show_the_brand_mark(ThemeKind theme, double w, double h, double textScale, string name)
    {
        await using var ui = await MobileHarness.StartAsync((w, h), new FakeMobilePlatform { TextScale = textScale });
        ui.Services.GetRequiredService<ThemeService>().SetTheme(theme);
        ui.Shell.ShowMailboxesCommand.Execute(null);
        await MobileHarness.Settle();
        ui.Capture("brand-mailboxes-" + name);
        AssertBrandMark(ui.View.GetVisualDescendants().OfType<MailboxesView>().First(v => v.IsEffectivelyVisible), ui.Window);

        ui.Mail.OpenSettingsCommand.Execute(null);
        await MobileHarness.Settle();
        var settings = ui.View.GetVisualDescendants().OfType<SettingsView>().Single(v => v.IsEffectivelyVisible);
        settings.GetVisualDescendants().OfType<BrandMark>().Single().BringIntoView();
        await MobileHarness.Settle();
        ui.Capture("brand-about-" + name);
        AssertBrandMark(settings, ui.Window);
    }

    private static void AssertBrandMark(Control view, Window window)
    {
        var mark = view.GetVisualDescendants().OfType<BrandMark>().Single();
        var wordmark = mark.GetVisualDescendants().OfType<Image>().Single();
        Assert.Same(Brand.Wordmark, wordmark.Source);
        Assert.Equal("HCG Mail", AutomationProperties.GetName(wordmark));
        Assert.Single(mark.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == Brand.Endorsement);
        AssertInProportionAndOnScreen(wordmark, window, minimumWidth: 160);
    }

    /// <summary>
    /// The control's own box has the image's proportions, so the artwork fills it: neither squeezed nor letterboxed.
    /// The transparent glow margin may reach past the text column, never past the screen edge.
    /// </summary>
    private static void AssertInProportionAndOnScreen(Image image, Window window, double minimumWidth)
    {
        Assert.True(image.IsEffectivelyVisible);
        var a = image.TranslatePoint(new Point(0, 0), window)!.Value;
        var b = image.TranslatePoint(new Point(image.Bounds.Width, image.Bounds.Height), window)!.Value;
        Assert.InRange((b.X - a.X) / (b.Y - a.Y), Brand.WordmarkAspectRatio - 0.08, Brand.WordmarkAspectRatio + 0.08);
        Assert.True(b.X - a.X >= minimumWidth, $"the wordmark is {b.X - a.X:F0} wide");
        Assert.True(a.X >= 0 && b.X <= window.Bounds.Width, $"the wordmark spans {a.X:F0}–{b.X:F0} of {window.Bounds.Width:F0}");
    }
}
