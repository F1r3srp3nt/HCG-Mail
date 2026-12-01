using Avalonia;
using Avalonia.Automation;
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
/// The welcome card a new user sees (no account): "Welcome to" followed by the official HCG Mail wordmark, read as one
/// heading "Welcome to HCG Mail"; no generic HCG logo and no second "HCG Mail" in text; readable in both themes and in a
/// narrow window, where the wordmark wraps below the text inside the card instead of being clipped or squeezed.
/// </summary>
public sealed class WelcomeHeadingTests
{
    [AvaloniaTheory]
    [InlineData(ThemeKind.HcgFuture, 1440.0, double.NaN, "welcome-dark-1440")]
    [InlineData(ThemeKind.HcgClassic, 1440.0, double.NaN, "welcome-light-1440")]
    [InlineData(ThemeKind.HcgFuture, 1040.0, 220.0, "welcome-dark-1040")]
    [InlineData(ThemeKind.HcgClassic, 1040.0, 220.0, "welcome-light-1040")]
    public async Task New_user_welcome_heading_is_welcome_to_and_the_wordmark(ThemeKind theme, double width, double sidebar, string name)
    {
        var dir = Directory.CreateTempSubdirectory("hcg-mail-welcome-").FullName;
        try
        {
            var paths = new AppPaths(dir);
            new JsonAppSettingsStore(paths, NullLogger<JsonAppSettingsStore>.Instance).Save(new AppSettings { Theme = theme });
            await using var services = AppServices.Build(new AppMode(IsPreview: false), s =>
            {
                s.AddSingleton(paths);
                s.AddSingleton<ICredentialVault>(new SessionCredentialVault());
                s.AddSingleton<IAccountStore>(new JsonAccountStore(paths, NullLogger<JsonAccountStore>.Instance));
                s.AddSingleton<IAppSettingsStore>(new JsonAppSettingsStore(paths, NullLogger<JsonAppSettingsStore>.Instance));
            });
            services.GetRequiredService<ThemeService>().ApplySaved();
            var vm = services.GetRequiredService<MainWindowViewModel>();
            var window = new MainWindow { DataContext = vm, Width = width, Height = 760 };
            window.Show();
            await vm.InitializeAsync();
            var nav = window.GetVisualDescendants().OfType<NavigationPane>().Single();
            if (!double.IsNaN(sidebar))
                ((Grid)nav.Parent!).ColumnDefinitions[0].Width = new GridLength(sidebar);
            await UiHarness.Settle(300);
            Assert.True(vm.ShowWelcome, "a new user (no account) sees the welcome card");

            var reader = window.GetVisualDescendants().OfType<ReaderPane>().Single();
            var heading = reader.FindControl<WrapPanel>("WelcomeHeading")!;
            var prefix = reader.FindControl<TextBlock>("WelcomePrefix")!;
            var wordmark = reader.FindControl<Image>("WelcomeWordmark")!;
            Assert.True(heading.IsEffectivelyVisible && prefix.IsEffectivelyVisible && wordmark.IsEffectivelyVisible);

            // Content and accessibility: one heading named "Welcome to HCG Mail"; its parts are hidden from screen readers.
            Assert.Equal("Welcome to", prefix.Text);
            Assert.Same(HCG.Mail.App.Brand.Wordmark, wordmark.Source);
            Assert.Equal("Welcome to HCG Mail", AutomationProperties.GetName(heading));
            Assert.Equal(1, AutomationProperties.GetHeadingLevel(heading));
            Assert.Equal(AccessibilityView.Raw, AutomationProperties.GetAccessibilityView(prefix));
            Assert.Equal(AccessibilityView.Raw, AutomationProperties.GetAccessibilityView(wordmark));
            Assert.DoesNotContain(reader.GetVisualDescendants().OfType<TextBlock>(),
                t => t.IsEffectivelyVisible && t.Text is { } x && x.Contains("Welcome to HCG Mail", StringComparison.OrdinalIgnoreCase));

            // Proportions kept, readable size, inside the card (wrapping in a narrow window, never clipped).
            var card = heading.FindAncestorOfType<Border>()!;
            var topLeft = wordmark.TranslatePoint(new Point(0, 0), card)!.Value;
            var bottomRight = wordmark.TranslatePoint(new Point(wordmark.Bounds.Width, wordmark.Bounds.Height), card)!.Value;
            var w = bottomRight.X - topLeft.X; var h = bottomRight.Y - topLeft.Y;
            Assert.InRange(w / h, HCG.Mail.App.Brand.WordmarkAspectRatio - 0.03, HCG.Mail.App.Brand.WordmarkAspectRatio + 0.03);
            Assert.InRange(h, 36, 40);                                      // never squeezed below its design size
            Assert.True(bottomRight.X <= card.Bounds.Width - 20, $"the wordmark ends at {bottomRight.X:F0} of a {card.Bounds.Width:F0} px card");
            var prefixRight = prefix.TranslatePoint(new Point(prefix.Bounds.Width, 0), card)!.Value.X;
            Assert.True(prefixRight <= card.Bounds.Width - 20, "the heading text is inside the card");
            UiHarness.Capture(window, name);
            window.Close();
            await vm.DisposeAsync();
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
