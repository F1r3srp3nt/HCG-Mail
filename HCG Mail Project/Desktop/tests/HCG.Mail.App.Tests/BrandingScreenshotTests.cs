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
/// The title bar and sidebar brand in both themes, at a wide window and at the minimum window width, with the sidebar at
/// its default and minimum width. Headless rendering has no system window chrome, so the title bar is shown explicitly;
/// real Windows and macOS windows are captured by the release workflows (display scaling, macOS screenshots).
/// Saves PNGs when HCG_MAIL_SCREENSHOT_DIR is set.
/// </summary>
public sealed class BrandingScreenshotTests
{
    [AvaloniaTheory]
    [InlineData(ThemeKind.HcgFuture, 1440, double.NaN, "brand-dark-1440")]
    [InlineData(ThemeKind.HcgFuture, 1040, 220.0, "brand-dark-1040-sidebar220")]
    [InlineData(ThemeKind.HcgClassic, 1440, double.NaN, "brand-light-1440")]
    [InlineData(ThemeKind.HcgClassic, 1040, 220.0, "brand-light-1040-sidebar220")]
    public async Task Title_bar_and_sidebar_brand(ThemeKind theme, double width, double sidebar, string name)
    {
        var dir = Directory.CreateTempSubdirectory("hcg-mail-brand-").FullName;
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
            var window = new MainWindow { DataContext = vm, Width = width, Height = 720 };
            window.Show();
            await vm.InitializeAsync();
            window.FindControl<Border>("TitleBar")!.IsVisible = true;   // no system chrome in headless rendering
            // The sidebar column itself, as dragging the splitter would set it (its minimum is 220).
            var nav = window.GetVisualDescendants().OfType<NavigationPane>().Single();
            if (!double.IsNaN(sidebar))
                ((Grid)nav.Parent!).ColumnDefinitions[0].Width = new GridLength(sidebar);
            await UiHarness.Settle(300);

            var title = window.FindControl<StackPanel>("TitleContent")!;
            var bar = window.FindControl<Border>("TitleBar")!;
            var titleLeft = title.TranslatePoint(new Avalonia.Point(0, 0), bar)!.Value.X;
            var titleRight = titleLeft + title.Bounds.Width;
            Assert.InRange(titleLeft + title.Bounds.Width / 2, bar.Bounds.Width / 2 - 1, bar.Bounds.Width / 2 + 1);   // centred
            Assert.True(titleLeft > 120 && titleRight < bar.Bounds.Width - 160,
                "the title keeps clear of macOS's traffic lights / Windows' caption text (left) and the caption buttons (right)");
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
