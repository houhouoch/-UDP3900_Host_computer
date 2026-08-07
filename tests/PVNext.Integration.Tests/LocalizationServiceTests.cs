using System.Globalization;
using PVNext.App.Localization;
using PVNext.Infrastructure;

namespace PVNext.Integration.Tests;

public sealed class LocalizationServiceTests
{
    [Fact]
    public void LanguageChangeUpdatesTextAndIsRestoredOnRestart()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        var root = Path.Combine(Path.GetTempPath(), $"pvnext-localization-{Guid.NewGuid():N}");

        try
        {
            var paths = new RuntimePaths(root);
            var localization = new LocalizationService(paths);

            localization.CurrentLanguage = localization.SupportedLanguages.Single(
                language => language.Code == LocalizationService.ChineseCode);

            Assert.Equal("连接", localization.Connect);
            Assert.Equal("已连接到 SIM::PVNEXT", localization.Format("ConnectedTo", "SIM::PVNEXT"));

            var restored = new LocalizationService(paths);
            Assert.Equal(LocalizationService.ChineseCode, restored.CurrentLanguage.Code);
            Assert.Equal("安全停止", restored.SafeStop);

            restored.CurrentLanguage = restored.SupportedLanguages.Single(
                language => language.Code == LocalizationService.EnglishCode);
            Assert.Equal("CONNECT", restored.Connect);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
            CultureInfo.DefaultThreadCurrentCulture = originalCulture;
            CultureInfo.DefaultThreadCurrentUICulture = originalUiCulture;

            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
