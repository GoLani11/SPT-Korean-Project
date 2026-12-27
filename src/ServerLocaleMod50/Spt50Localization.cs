using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Utils.Json;

namespace GoLani.KoreanLocalization;

/// <summary>
/// SPT 5.0 moved quest, dialogue and shop texts out of the global locale, so all five sources are
/// patched in memory. Files under SPT_Data are never modified.
/// </summary>
/// <remarks>Created by <see cref="KoreanLocalizationMod"/> of the loader assembly, which the server knows.</remarks>
public class Spt50Localization(
    ISptLogger<KoreanLocalizationMod> logger,
    LocaleTable localeTable,
    TemplateTable templateTable,
    ShopTable shopTable)
    : IServerLocalization
{
    private const string KoreanName = "한국어 (Korean)";
    private const string BilingualName = "한국어 (한영 병기)";

    // The game sends players to the website of the official game to reset a profile, SPT to its launcher. The server
    // replaces this text with its own English in every language, after our Korean is in place.
    private const string ServerEnglish = "To access story tasks, you have to wipe your profile in the SPT launcher.";
    private const string ServerKorean = "스토리 퀘스트를 이용하려면 SPT 런처에서 프로필을 초기화해야 합니다.";
    private static readonly string[] ServerKeys = ["UI/MainQuests/PvEWipeRequired", "UI/mainquest/pvewiperequired"];

    /// <summary>Read once and shared by both editions.</summary>
    private readonly Lazy<Dictionary<string, string>> _global =
        new(() => LocalePatcher.Load(LocalePatcher.PackagedLocaleDirectory, "global.kr.json"));

    public void ApplyKorean()
    {
        var directory = LocalePatcher.PackagedLocaleDirectory;

        // Read everything first so a broken package never leaves a half-translated database.
        var global = _global.Value;
        var quests = LocalePatcher.Load(directory, "quests.kr.json");
        var dialogue = LocalePatcher.Load(directory, "dialogue.kr.json");
        var shop = LocalePatcher.Load(directory, "shop.kr.json");
        var menu = LocalePatcher.Load(directory, "menu.kr.json");

        if (!localeTable.Global.TryGetValue(LocalePatcher.KoreanLocaleId, out var koreanGlobal))
        {
            throw new InvalidDataException("서버에 한국어(kr) 전역 로케일이 없습니다.");
        }

        koreanGlobal.AddTransformer(texts =>
        {
            if (texts is not null)
            {
                LocalePatcher.Overlay(texts, global);
            }

            return texts;
        });

        if (localeTable.Menu.TryGetValue(LocalePatcher.KoreanLocaleId, out var koreanMenu))
        {
            LocalePatcher.OverlayMenu(koreanMenu, menu);
        }

        localeTable.Languages[LocalePatcher.KoreanLocaleId] = KoreanName;

        var questKeys = new HashSet<string>();
        foreach (var quest in templateTable.Quests.Values)
        {
            LocalePatcher.OverlayOwned(quest.Localization, quests, questKeys);
        }

        var dialogueKeys = new HashSet<string>();
        foreach (var element in templateTable.Dialogue.Elements)
        {
            LocalePatcher.OverlayOwned(element.LocalizationDictionary, dialogue, dialogueKeys);
        }

        var shopCount = LocalePatcher.OverlayOwned(shopTable.Content.Locale, shop);

        // The only line on a normal start.
        logger.Success("고라니 SPT 한글화 프로젝트가 정상적으로 적용되었습니다. 재밌는 SPT 되세요!");
        WarnWhenIncomplete("퀘스트", questKeys.Count, quests.Count);
        WarnWhenIncomplete("대화", dialogueKeys.Count, dialogue.Count);
        WarnWhenIncomplete("상점", shopCount, shop.Count);
    }

    public void TranslateServerTexts()
    {
        if (!localeTable.Global.TryGetValue(LocalePatcher.KoreanLocaleId, out var korean))
        {
            return;
        }

        korean.AddTransformer(texts =>
        {
            foreach (var key in ServerKeys)
            {
                // Another text comes from a newer server or another mod.
                if (texts?.GetValueOrDefault(key) == ServerEnglish)
                {
                    texts[key] = ServerKorean;
                }
            }

            return texts;
        });
    }

    /// <summary>Adds the Korean-English edition as its own game language.</summary>
    public void AddBilingualLanguage()
    {
        var global = LocalePatcher.LoadBilingual(
            LocalePatcher.PackagedLocaleDirectory, "global.kr-en.json", _global.Value);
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
        LocalePatcher.InsertBilingualLanguage(localeTable.Languages, BilingualName);
    }

    private void WarnWhenIncomplete(string source, int applied, int expected)
    {
        if (applied < expected)
        {
            logger.Warning($"{source} 번역 {expected - applied}개는 현재 서버 데이터에 없어 적용하지 않았습니다.");
        }
    }
}
