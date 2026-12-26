using System.Text.Encodings.Web;
using System.Text.Json;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Locales;

namespace GoLani.KoreanLocalization.Probe;

public record ProbeMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.golani.korean.probe";
    public string Name { get; init; } = "SPT Korean Localization Probe";
    public string Author { get; init; } = "Golani";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("1.0.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~5.0.0");
    public bool HasPrepatcher { get; init; }
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
}

/// <summary>Changes texts of the game in every language, as early as other mods can.</summary>
[Injectable(TypePriority = OnLoadOrder.Preload + 1)]
public class EarlyMod(LocaleTable localeTable, TemplateTable templateTable) : IOnLoad
{
    public const string GlobalKey = "5447a9cd4bdc2dbd208b4567 Name";
    public const string QuestKey = "657315ddab5a49b71f098853 name";
    public const string Addition = " (다른 모드)";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        foreach (var locale in localeTable.Global.Values)
        {
            locale.AddTransformer(texts =>
            {
                texts![GlobalKey] += Addition;
                return texts;
            });
        }

        foreach (var texts in templateTable.Quests.Values.SelectMany(quest => quest.Localization?.Values.ToArray() ?? []))
        {
            if (texts.ContainsKey(QuestKey))
            {
                texts[QuestKey] += Addition;
            }
        }

        return Task.CompletedTask;
    }
}

/// <summary>Adds texts the way an item or quest mod does, between the two steps of the localization mod.</summary>
[Injectable(TypePriority = OnLoadOrder.PostLoad + 1000)]
public class OtherMod(LocaleTable localeTable, TemplateTable templateTable) : IOnLoad
{
    public const string TextKey = "korean-probe text";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        localeTable.Global["kr"].AddTransformer(texts =>
        {
            texts![TextKey] = "다른 모드의 문구";
            return texts;
        });
        templateTable.Quests.Values.First(quest => quest.Localization?.ContainsKey("kr") == true)
            .Localization!["kr"][TextKey] = "다른 모드의 문구";
        return Task.CompletedTask;
    }
}

/// <summary>Dumps the texts of both Korean languages after every other mod has loaded.</summary>
[Injectable(TypePriority = int.MaxValue)]
public class LocaleProbeMod(
    LocaleService localeService,
    LocaleTable localeTable,
    TemplateTable templateTable,
    ShopTable shopTable)
    : IOnLoad
{
    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var report = new Dictionary<string, object>
        {
            ["kr"] = Collect("kr"),
            ["kr-en"] = Collect("kr-en"),
            ["english"] = localeService.GetLocaleDb("en"),
            ["languages"] = localeTable.Languages,
        };

        var directory = Path.GetDirectoryName(typeof(LocaleProbeMod).Assembly.Location)!;
        var temporary = Path.Combine(directory, "report.tmp");
        await using (var stream = File.Create(temporary))
        {
            var options = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            await JsonSerializer.SerializeAsync(stream, report, options, cancellationToken);
        }

        File.Move(temporary, Path.Combine(directory, "report.json"), overwrite: true);
    }

    private Dictionary<string, object> Collect(string locale)
    {
        var quests = new Dictionary<string, string>();
        foreach (var quest in templateTable.Quests.Values)
        {
            Merge(quests, quest.Localization, locale);
        }

        var dialogue = new Dictionary<string, string>();
        foreach (var element in templateTable.Dialogue.Elements)
        {
            Merge(dialogue, element.LocalizationDictionary, locale);
        }

        var shop = new Dictionary<string, string>();
        Merge(shop, shopTable.Content.Locale, locale);

        return new Dictionary<string, object>
        {
            // Read from the table itself: the locale service answers with English for an unknown language.
            ["global"] = localeTable.Global[locale].Value!,
            ["quests"] = quests,
            ["dialogue"] = dialogue,
            ["shop"] = shop,
            ["menu"] = localeTable.Menu[locale]["menu"],
        };
    }

    private static void Merge<TKey>(
        Dictionary<string, string> target, Dictionary<string, Dictionary<TKey, string>>? languages, string locale)
        where TKey : notnull
    {
        if (languages is null || !languages.TryGetValue(locale, out var texts))
        {
            return;
        }

        foreach (var (key, value) in texts)
        {
            target[key.ToString()!] = value;
        }
    }
}
