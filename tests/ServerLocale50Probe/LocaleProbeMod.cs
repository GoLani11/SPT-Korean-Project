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

/// <summary>Dumps the Korean texts the server is about to serve, after every other mod has loaded.</summary>
[Injectable(TypePriority = OnLoadOrder.PostLoad + 1000)]
public class LocaleProbeMod(
    LocaleService localeService,
    LocaleTable localeTable,
    TemplateTable templateTable,
    ShopTable shopTable)
    : IOnLoad
{
    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var quests = new Dictionary<string, string>();
        foreach (var quest in templateTable.Quests.Values)
        {
            Merge(quests, quest.Localization);
        }

        var dialogue = new Dictionary<string, string>();
        foreach (var element in templateTable.Dialogue.Elements)
        {
            Merge(dialogue, element.LocalizationDictionary);
        }

        var shop = new Dictionary<string, string>();
        Merge(shop, shopTable.Content.Locale);

        var report = new Dictionary<string, object>
        {
            ["global"] = localeService.GetLocaleDb("kr"),
            ["english"] = localeService.GetLocaleDb("en"),
            ["quests"] = quests,
            ["dialogue"] = dialogue,
            ["shop"] = shop,
            ["menu"] = localeTable.Menu["kr"]["menu"],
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

    private static void Merge<TKey>(Dictionary<string, string> target, Dictionary<string, Dictionary<TKey, string>>? languages)
        where TKey : notnull
    {
        if (languages is null || !languages.TryGetValue("kr", out var texts))
        {
            return;
        }

        foreach (var (key, value) in texts)
        {
            target[key.ToString()!] = value;
        }
    }
}
