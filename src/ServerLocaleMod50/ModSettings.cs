using System.Text.Json;

namespace GoLani.KoreanLocalization;

/// <summary>User choices read from config.json next to the mod DLL.</summary>
public sealed record ModSettings
{
    public const string FileName = "config.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    /// <summary>Shows English next to item names, quest names, objectives and exits.</summary>
    public bool Bilingual { get; init; }

    /// <summary>A missing file means the default Korean edition. A broken file throws JsonException.</summary>
    public static ModSettings Load(string directory)
    {
        var path = Path.Combine(directory, FileName);
        if (!File.Exists(path))
        {
            return new ModSettings();
        }

        return JsonSerializer.Deserialize<ModSettings>(File.ReadAllText(path), Options) ?? new ModSettings();
    }
}
