using System.Text.Json;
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
    public SemanticVersioning.Version Version { get; init; } = new("2.3.0");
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
[Injectable(TypePriority = OnLoadOrder.PostLoad + 1)]
public class KoreanLocalizationMod(
    ISptLogger<KoreanLocalizationMod> logger,
    LocaleTable localeTable,
    TemplateTable templateTable,
    ShopTable shopTable)
    : IOnLoad
{
    private const string KoreanLocaleName = "한국어 (Korean)";
    private const string BilingualLocaleName = "한국어 (한영 병기)";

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
        var modDirectory = Path.GetDirectoryName(typeof(KoreanLocalizationMod).Assembly.Location)
            ?? throw new InvalidOperationException("모드 폴더를 찾을 수 없습니다.");
        var localeDirectory = Path.Combine(modDirectory, "locale");
        var bilingual = ReadSettings(modDirectory).Bilingual;

        // Read everything first so a broken package never leaves a half-translated database.
        var global = LocalePatcher.LoadSource(localeDirectory, "global", bilingual);
        var quests = LocalePatcher.LoadSource(localeDirectory, "quests", bilingual);
        var dialogue = LocalePatcher.LoadSource(localeDirectory, "dialogue", bilingual);
        var shop = LocalePatcher.LoadSource(localeDirectory, "shop", bilingual);
        var menu = LocalePatcher.LoadSource(localeDirectory, "menu", bilingual);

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

        localeTable.Languages[LocalePatcher.KoreanLocaleId] = bilingual ? BilingualLocaleName : KoreanLocaleName;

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
            $"적용한 항목({(bilingual ? "한영 병기판" : "한글판")}): 전역 {global.Count}, 퀘스트 {questKeys.Count}/{quests.Count}, "
            + $"대화 {dialogueKeys.Count}/{dialogue.Count}, 상점 {shopCount}/{shop.Count}, 메뉴 {menu.Count}");
        WarnWhenIncomplete("퀘스트", questKeys.Count, quests.Count);
        WarnWhenIncomplete("대화", dialogueKeys.Count, dialogue.Count);
        WarnWhenIncomplete("상점", shopCount, shop.Count);
    }

    private ModSettings ReadSettings(string modDirectory)
    {
        try
        {
            return ModSettings.Load(modDirectory);
        }
        catch (JsonException exception)
        {
            logger.Warning($"{ModSettings.FileName} 형식이 잘못되어 한글판을 적용합니다: {exception.Message}");
            return new ModSettings();
        }
    }

    private void WarnWhenIncomplete(string source, int applied, int expected)
    {
        if (applied < expected)
        {
            logger.Warning($"{source} 번역 {expected - applied}개는 현재 서버 데이터에 없어 적용하지 않았습니다.");
        }
    }
}
