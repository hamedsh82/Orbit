using System.Globalization;
using BrimDeck.Core;

internal static class LanguageTests
{
    public static void Run(string root, Action<string, bool> check)
    {
        string[] chinese = ["zh-CN", "zh-TW", "zh-HK", "zh-SG", "zh-Hans-CN", "zh-Hant-TW"];
        string[] other = ["en-US", "en-GB", "ja-JP", "fr-FR", "ko-KR"];
        var unknown = new DeckSettings { Language = "fr-FR" }; unknown.Normalize();
        check("SystemLanguage maps all Chinese locales to en-US and others to en-US, and unknown saved languages normalize to English",
            chinese.All(name => Loc.SystemLanguage(new CultureInfo(name)) == Loc.English)
            && other.All(name => Loc.SystemLanguage(new CultureInfo(name)) == Loc.English)
            && unknown.Language == Loc.English);

        var fresh = new SettingsStore(Path.Combine(root, "language-first"), "0.1.0");
        var first = fresh.Load();
        bool firstDetected = fresh.IsFirstStart && first.Language == Loc.SystemLanguage();
        first.Language = Loc.Chinese; fresh.Save(first);
        var second = new SettingsStore(fresh.DirectoryPath, "0.1.0");
        check("Legacy language selections normalize to English",
            firstDetected && second.Load().Language == Loc.English && !second.IsFirstStart);

        var upgrade = new SettingsStore(Path.Combine(root, "language-upgrade"), "0.2.0");
        Directory.CreateDirectory(upgrade.DirectoryPath);
        File.WriteAllText(upgrade.FilePath, """{"AppVersion":"0.1.0","Language":"zh-CN","Width":900}""");
        bool keepsZh = upgrade.Load().Language == Loc.English && !upgrade.IsFirstStart;
        File.WriteAllText(upgrade.FilePath, """{"AppVersion":"0.1.0","Language":"en-US"}""");
        bool keepsEn = upgrade.Load().Language == Loc.English;
        File.WriteAllText(upgrade.FilePath, """{"Width":900}""");
        bool legacyZh = upgrade.Load().Language == Loc.English && !upgrade.IsFirstStart;
        File.WriteAllText(upgrade.FilePath, "{ not json");
        var broken = upgrade.Load();
        check("Upgrades normalize saved/legacy language, while unreadable settings fall back to system language with a warning",
            keepsZh && keepsEn && legacyZh && upgrade.IsFirstStart && broken.Language == Loc.SystemLanguage() && upgrade.LoadWarning is not null);

        bool englishOk;
        try
        {
            Loc.Use(Loc.English);
            englishOk = Loc.T("设置", "Settings") == "Settings" && !upgrade.LoadWarning!.Any(c => c is >= '一' and <= '鿿')
                && Loc.Label("我的额度") == "我的额度" && Loc.Label("Monthly") == "Monthly";
        }
        finally { Loc.Use(Loc.Chinese); }
        check("Loc.T and LoadWarning follow active language while custom labels pass through verbatim",
            englishOk && Loc.Label("5 小时额度") == "5-hour limit" && Loc.T("设置", "Settings") == "Settings");
    }
}
