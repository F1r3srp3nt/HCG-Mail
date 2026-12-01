using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using HCG.Mail.App.Services;
using HCG.Mail.App.ViewModels;
using HCG.Mail.App.Views;
using HCG.Mail.Core.Accounts;
using HCG.Mail.Core.Security;
using HCG.Mail.Core.Settings;
using HCG.Mail.Infrastructure;
using HCG.Mail.Infrastructure.Credentials;
using HCG.Mail.Infrastructure.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace HCG.Mail.App.Tests;

/// <summary>
/// What a person sees in the Public Beta, window by window (physical Windows feedback on 1.0.0-beta.1): no Microsoft or
/// Google sign-in anywhere (the integrations are kept in the code, hidden by the release capability), IMAP/SMTP as the way
/// to add a mailbox, and exactly one HCG Mail wordmark in the main window.
/// </summary>
public sealed class PublicBetaSurfaceTests
{
    private static readonly string[] Forbidden =
    [
        "Add Microsoft", "Add Google", "Microsoft sign-in", "Google sign-in", "Microsoft sign in", "Google sign in",
        "Sign in with Microsoft", "Sign in with Google", "sign in with a Microsoft", "sign in with a Google", "OAuth",
    ];

    private static IReadOnlyList<string> VisibleTexts(Avalonia.Visual root) =>
        root.GetVisualDescendants()
            .OfType<Control>()
            .Where(c => c.IsEffectivelyVisible)
            .Select(c => c switch
            {
                TextBlock t => t.Text,
                ContentControl { Content: string s } => s,
                TextBox t => t.Watermark,
                _ => null,
            })
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s!)
            .ToList();

    private static void AssertNoSignInOffer(Avalonia.Visual root, string where)
    {
        var offending = VisibleTexts(root).Where(t => Forbidden.Any(f => t.Contains(f, StringComparison.OrdinalIgnoreCase))).ToList();
        Assert.True(offending.Count == 0, $"{where} shows: {string.Join(" | ", offending)}");
        var buttons = root.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.Name is { } n &&
            (n.Contains("Microsoft", StringComparison.Ordinal) || n.Contains("Google", StringComparison.Ordinal))).Select(b => b.Name).ToList();
        Assert.True(buttons.Count == 0, $"{where} shows the buttons {string.Join(", ", buttons)}");
    }

    [AvaloniaFact]
    public async Task Public_beta_offers_no_microsoft_or_google_sign_in_anywhere_and_shows_one_wordmark()
    {
        var dir = Directory.CreateTempSubdirectory("hcg-mail-public-surface-").FullName;
        try
        {
            Assert.False(AppServices.Capabilities.MicrosoftSignIn);
            Assert.False(AppServices.Capabilities.GoogleSignIn);
            var paths = new AppPaths(dir);
            await using var services = AppServices.Build(new AppMode(IsPreview: false), s =>
            {
                s.AddSingleton(paths);
                s.AddSingleton<ICredentialVault>(new SessionCredentialVault());
                s.AddSingleton<IAccountStore>(new JsonAccountStore(paths, NullLogger<JsonAccountStore>.Instance));
                s.AddSingleton<IAppSettingsStore>(new JsonAppSettingsStore(paths, NullLogger<JsonAppSettingsStore>.Instance));
            });
            services.GetRequiredService<ThemeService>().ApplySaved();
            var vm = services.GetRequiredService<MainWindowViewModel>();
            var window = new MainWindow { DataContext = vm, Width = 1440, Height = 900 };
            services.GetRequiredService<DialogService>().Attach(window);
            window.Show();
            await vm.InitializeAsync();
            await UiHarness.Settle(400);

            // Main window, welcome card: IMAP/SMTP only, one wordmark (the sidebar brand mark).
            Assert.True(vm.ShowWelcome);
            AssertNoSignInOffer(window, "The main window");
            Assert.Contains("IMAP and SMTP", vm.WelcomeText);
            AssertOneWordmark(window);
            UiHarness.Capture(window, "beta2-welcome-future");
            AssertBrandMarkFitsTheSidebar(window);
            AssertTitleBar(window);

            // Every Settings page.
            var settings = new SettingsViewModel(services.GetRequiredService<AppSettingsService>(), services.GetRequiredService<ThemeService>(),
                services.GetRequiredService<IDialogService>(), paths, services.GetRequiredService<ICredentialVault>(), vm);
            var settingsWindow = new SettingsWindow { DataContext = settings, Width = 900, Height = 660 };
            settingsWindow.Show();
            await UiHarness.Settle(200);
            var tabs = settingsWindow.GetVisualDescendants().OfType<TabControl>().First();
            for (var i = 0; i < tabs.ItemCount; i++)
            {
                tabs.SelectedIndex = i;
                await UiHarness.Settle(80);
                AssertNoSignInOffer(settingsWindow, $"Settings › {(tabs.SelectedItem as TabItem)?.Header}");
            }
            settingsWindow.Close();

            // Add account, as opened from the welcome card, including the notice for an Outlook.com address.
            _ = vm.AddAccountCommand.ExecuteAsync(null);
            await UiHarness.Settle(300);
            var setupWindow = Assert.Single(window.OwnedWindows.OfType<AccountSetupWindow>());
            AssertNoSignInOffer(setupWindow, "Add account");
            var setup = (AccountSetupViewModel)setupWindow.DataContext!;
            setup.EmailAddress = "someone@outlook.com";
            await UiHarness.Settle(120);
            Assert.NotNull(setup.ProviderNotice);
            AssertNoSignInOffer(setupWindow, "Add account with an Outlook.com address");
            UiHarness.Capture(setupWindow, "beta2-account-setup-outlook-notice");
            setupWindow.Close();

            window.Close();
            await vm.DisposeAsync();
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    /// <summary>
    /// Exactly one HCG Mail wordmark: the official wordmark image in the sidebar brand mark, with "HCG Mail" as its
    /// accessible name. No second wordmark (image or "HCG MAIL" text) anywhere else in the window.
    /// </summary>
    private static void AssertOneWordmark(Window window)
    {
        // The sidebar brand mark; and, only while the welcome card is shown, its heading ("Welcome to" + wordmark).
        var images = window.GetVisualDescendants().OfType<Image>()
            .Where(i => i.IsEffectivelyVisible && ReferenceEquals(i.Source, HCG.Mail.App.Brand.Wordmark)).ToList();
        var wordmark = Assert.Single(images, i => i.FindAncestorOfType<BrandMark>() is not null);
        Assert.All(images.Where(i => i != wordmark), i => Assert.Equal("WelcomeWordmark", i.Name));
        Assert.Equal("HCG Mail", Avalonia.Automation.AutomationProperties.GetName(wordmark));
        // The generic HCG logo is not shown in the main window any more.
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Image>(),
            i => i.IsEffectivelyVisible && i.Source is Avalonia.Media.Imaging.Bitmap b && !ReferenceEquals(b, HCG.Mail.App.Brand.Wordmark)
                 && !ReferenceEquals(b, HCG.Mail.App.Brand.AppIcon) && b.PixelSize.Width == 562 && b.PixelSize.Height == 240);
        // No second wordmark as text (the title bar's "HCG Mail" is the window title, not a wordmark).
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "HCG MAIL");
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "HAKMI CAPITAL GROUP");
        var endorsement = window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == HCG.Mail.App.Brand.Endorsement);
        Assert.True(endorsement.IsEffectivelyVisible);
        Assert.Equal("a Hakmi Capital Group Product", endorsement.Text);
    }

    /// <summary>
    /// The whole brand mark ends inside the sidebar at its default width and at its minimum width (220): the wordmark
    /// scales down as a whole, the endorsement stays smaller than the wordmark and starts under its first letter.
    /// </summary>
    private static void AssertBrandMarkFitsTheSidebar(MainWindow window)
    {
        var nav = window.GetVisualDescendants().OfType<NavigationPane>().Single();
        var brand = nav.GetVisualDescendants().OfType<BrandMark>().Single();
        var wordmark = brand.GetVisualDescendants().OfType<Image>().Single();
        var endorsement = brand.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == HCG.Mail.App.Brand.Endorsement);
        foreach (var width in new[] { 256.0, 220.0 })
        {
            nav.Width = width;
            window.UpdateLayout();
            var imageLeft = wordmark.TranslatePoint(new Avalonia.Point(0, 0), nav)!.Value;
            var imageRight = wordmark.TranslatePoint(new Avalonia.Point(wordmark.Bounds.Width, wordmark.Bounds.Height), nav)!.Value;
            var textLeft = endorsement.TranslatePoint(new Avalonia.Point(0, 0), nav)!.Value.X;
            var textRight = endorsement.TranslatePoint(new Avalonia.Point(endorsement.Bounds.Width, endorsement.Bounds.Height), nav)!.Value;
            Assert.True(imageRight.X <= width - 10, $"at a {width} px sidebar the wordmark ends at {imageRight.X:F1} px (clipped)");
            Assert.True(textRight.X <= width - 10, $"at a {width} px sidebar the endorsement ends at {textRight.X:F1} px (clipped)");
            var renderedWidth = imageRight.X - imageLeft.X;
            var renderedHeight = imageRight.Y - imageLeft.Y;
            Assert.InRange(renderedWidth / renderedHeight, HCG.Mail.App.Brand.WordmarkAspectRatio - 0.03, HCG.Mail.App.Brand.WordmarkAspectRatio + 0.03);
            var lettersLeft = imageLeft.X + HCG.Mail.App.Brand.WordmarkLetterInset * renderedWidth;
            Assert.InRange(textLeft, lettersLeft - 2, lettersLeft + 2);
            var textHeight = textRight.Y - endorsement.TranslatePoint(new Avalonia.Point(0, 0), nav)!.Value.Y;
            Assert.True(textHeight < renderedHeight / 2.5, $"the endorsement ({textHeight:F1} px) is secondary to the wordmark ({renderedHeight:F1} px)");
        }
        nav.Width = double.NaN;
        window.UpdateLayout();
    }

    /// <summary>
    /// The title bar shows the app icon and the plain product name, centred and not hit-testable (the bar drags the
    /// window); the window title and the application name stay "HCG Mail".
    /// </summary>
    private static void AssertTitleBar(MainWindow window)
    {
        Assert.Equal("HCG Mail", window.Title);
        Assert.Equal("HCG Mail", Application.Current!.Name);
        var content = window.FindControl<StackPanel>("TitleContent")!;
        Assert.False(content.IsHitTestVisible, "the title content must not block dragging the window");
        Assert.Equal(Avalonia.Layout.HorizontalAlignment.Center, content.HorizontalAlignment);
        Assert.Equal("HCG Mail", window.FindControl<TextBlock>("TitleText")!.Text);
        Assert.Same(HCG.Mail.App.Brand.AppIcon, window.FindControl<Image>("TitleIcon")!.Source);
        Assert.Equal(Avalonia.Automation.AccessibilityView.Raw,
            Avalonia.Automation.AutomationProperties.GetAccessibilityView(window.FindControl<Image>("TitleIcon")!));
    }

    [AvaloniaFact]
    public async Task Light_theme_shows_the_wordmark_without_a_backing_plate_and_the_title_bar_name()
    {
        var dir = Directory.CreateTempSubdirectory("hcg-mail-public-classic-").FullName;
        try
        {
            var paths = new AppPaths(dir);
            new JsonAppSettingsStore(paths, NullLogger<JsonAppSettingsStore>.Instance).Save(new AppSettings { Theme = ThemeKind.HcgClassic });
            await using var services = AppServices.Build(new AppMode(IsPreview: false), s =>
            {
                s.AddSingleton(paths);
                s.AddSingleton<ICredentialVault>(new SessionCredentialVault());
                s.AddSingleton<IAccountStore>(new JsonAccountStore(paths, NullLogger<JsonAccountStore>.Instance));
                s.AddSingleton<IAppSettingsStore>(new JsonAppSettingsStore(paths, NullLogger<JsonAppSettingsStore>.Instance));
            });
            services.GetRequiredService<ThemeService>().ApplySaved();
            var vm = services.GetRequiredService<MainWindowViewModel>();
            var window = new MainWindow { DataContext = vm, Width = 1440, Height = 900 };
            window.Show();
            await vm.InitializeAsync();
            await UiHarness.Settle(400);

            var brand = window.GetVisualDescendants().OfType<BrandMark>().Single(b => b.IsEffectivelyVisible);
            Assert.DoesNotContain(brand.GetVisualDescendants().OfType<Border>(),
                plate => plate.Background is Avalonia.Media.ISolidColorBrush b && b.Color.A != 0);
            AssertOneWordmark(window);
            AssertTitleBar(window);
            UiHarness.Capture(window, "beta2-welcome-classic");
            window.Close();
            await vm.DisposeAsync();
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
