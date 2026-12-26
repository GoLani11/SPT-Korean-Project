using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace GoLani.KoreanLocalization;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.golani.korean";
    public string Name { get; init; } = "SPT Korean Localization";
    public string Author { get; init; } = "Golani";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("2.4.7");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~5.0.0");
    public bool HasPrepatcher { get; init; }
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
}

/// <summary>
/// SPT 5.0 moved quest, dialogue and shop texts out of the global locale, so all five sources are
/// patched in memory. Files under SPT_Data are never modified.
/// </summary>
/// <remarks>
/// It runs before other mods. They then change our Korean the same way as the other languages, instead of having
/// their changes to texts of the game overwritten.
/// </remarks>
[Injectable(TypePriority = LoadPriority)]
public class KoreanLocalizationMod(
    ISptLogger<KoreanLocalizationMod> logger,
    PackagedGlobalTexts packagedTexts,
    LocaleTable localeTable,
    TemplateTable templateTable,
    ShopTable shopTable)
    : IOnLoad
{
    public const int LoadPriority = OnLoadOrder.Preload - 1;
    private const string KoreanLocaleName = "한국어 (Korean)";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            Apply();
        }
        catch (Exception exception)
        {
            // A localization failure must not stop the server; the game keeps its official Korean.
            logger.Error($"고라니 SPT 한글화 적용 중 오류가 발생했습니다: {exception.Message}");
            logger.Error(exception.StackTrace ?? string.Empty);
        }

        return Task.CompletedTask;
    }

    private void Apply()
    {
        var directory = LocalePatcher.PackagedLocaleDirectory;

        // Read everything first so a broken package never leaves a half-translated database.
        var global = packagedTexts.Korean;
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

        localeTable.Languages[LocalePatcher.KoreanLocaleId] = KoreanLocaleName;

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

        logger.Success("고라니 SPT 한글화 프로젝트가 정상적으로 적용되었습니다. 재밌는 SPT 되세요!");
        logger.Info(
            $"적용한 항목(한글판): 전역 {global.Count}, 퀘스트 {questKeys.Count}/{quests.Count}, "
            + $"대화 {dialogueKeys.Count}/{dialogue.Count}, 상점 {shopCount}/{shop.Count}, 메뉴 {menu.Count}");
        WarnWhenIncomplete("퀘스트", questKeys.Count, quests.Count);
        WarnWhenIncomplete("대화", dialogueKeys.Count, dialogue.Count);
        WarnWhenIncomplete("상점", shopCount, shop.Count);
    }

    private void WarnWhenIncomplete(string source, int applied, int expected)
    {
        if (applied < expected)
        {
            logger.Warning($"{source} 번역 {expected - applied}개는 현재 서버 데이터에 없어 적용하지 않았습니다.");
        }
    }
}
