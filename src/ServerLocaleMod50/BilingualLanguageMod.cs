using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Utils.Json;

namespace GoLani.KoreanLocalization;

/// <summary>
/// Adds the Korean-English edition as its own game language. It runs after other mods so that their items
/// and quests, which know nothing about this language, are copied from Korean.
/// </summary>
[Injectable(TypePriority = LoadPriority)]
public class BilingualLanguageMod(
    ISptLogger<BilingualLanguageMod> logger,
    PackagedGlobalTexts packagedTexts,
    LocaleTable localeTable,
    TemplateTable templateTable,
    ShopTable shopTable)
    : IOnLoad
{
    public const int LoadPriority = int.MaxValue - 1;
    private const string LanguageName = "한국어 (한영 병기)";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            Register();
        }
        catch (Exception exception)
        {
            // The Korean edition does not depend on this one and stays available.
            logger.Error($"한영 병기판을 등록하지 못했습니다: {exception.Message}");
            logger.Error(exception.StackTrace ?? string.Empty);
        }

        return Task.CompletedTask;
    }

    private void Register()
    {
        var global = LocalePatcher.LoadBilingual(
            LocalePatcher.PackagedLocaleDirectory, "global.kr-en.json", packagedTexts.Korean);
        var koreanGlobal = localeTable.Global[LocalePatcher.KoreanLocaleId];
        var koreanMenu = localeTable.Menu[LocalePatcher.KoreanLocaleId];

        // Not cached: a text added to the Korean table later must reach this language as well.
        localeTable.Global[LocalePatcher.BilingualLocaleId] = new LazyLoad<GlobalLocaleDictionary>(() =>
        {
            var texts = new GlobalLocaleDictionary();
            LocalePatcher.CopyWithEnglish(koreanGlobal.Value ?? [], texts, global);
            return texts;
        }, cacheValue: false);
        localeTable.Menu[LocalePatcher.BilingualLocaleId] = koreanMenu;

        // Quests show English in the Korean edition as well, so both editions use one table.
        foreach (var quest in templateTable.Quests.Values)
        {
            LocalePatcher.ShareKorean(quest.Localization);
        }

        foreach (var element in templateTable.Dialogue.Elements)
        {
            LocalePatcher.ShareKorean(element.LocalizationDictionary);
        }

        LocalePatcher.ShareKorean(shopTable.Content.Locale);

        // Listed last, so the game never offers a language whose texts are missing.
        LocalePatcher.InsertBilingualLanguage(localeTable.Languages, LanguageName);
        logger.Info($"게임 설정에서 {LanguageName}도 선택할 수 있습니다.");
    }
}
