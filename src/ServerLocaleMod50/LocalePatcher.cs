using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace GoLani.KoreanLocalization;

/// <summary>Dictionary operations shared by the five SPT 5.0 text sources.</summary>
public static class LocalePatcher
{
    public const string KoreanLocaleId = "kr";
    public const string FallbackLocaleId = "en";

    /// <summary>Overwrites every patched key. Keys owned by other mods stay untouched.</summary>
    public static int Overlay(IDictionary<string, string> target, IReadOnlyDictionary<string, string> patch)
    {
        foreach (var (key, value) in patch)
        {
            target[key] = value;
        }

        return patch.Count;
    }

    /// <summary>
    /// Patches the Korean table of one language-keyed localization block. Only keys the block already
    /// owns in Korean or English are written, so a quest or dialogue never receives foreign text.
    /// </summary>
    public static int OverlayOwned<TKey>(
        IDictionary<string, Dictionary<TKey, string>>? languages,
        IReadOnlyDictionary<string, string> patch,
        ISet<string>? applied = null)
        where TKey : notnull
    {
        if (languages is null || languages.Count == 0)
        {
            return 0;
        }

        if (!TryGet(languages, KoreanLocaleId, out var korean))
        {
            korean = [];
        }

        var keys = new HashSet<TKey>(korean.Keys);
        if (TryGet(languages, FallbackLocaleId, out var english))
        {
            keys.UnionWith(english.Keys);
        }

        var count = 0;
        foreach (var key in keys)
        {
            var name = key.ToString();
            if (name is null || !patch.TryGetValue(name, out var value))
            {
                continue;
            }

            korean[key] = value;
            applied?.Add(name);
            count++;
        }

        if (count > 0)
        {
            languages[KoreanLocaleId] = korean;
        }

        return count;
    }

    /// <summary>Rebuilds the nested "menu" object, which the server keeps as an untyped JSON value.</summary>
    public static int OverlayMenu(IDictionary<string, object> menuLocale, IReadOnlyDictionary<string, string> patch)
    {
        const string section = "menu";
        var texts = new Dictionary<string, object?>();
        if (menuLocale.TryGetValue(section, out var current))
        {
            var element = current is JsonElement json ? json : JsonSerializer.SerializeToElement(current);
            if (element.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in element.EnumerateObject())
                {
                    texts[property.Name] = property.Value.Clone();
                }
            }
        }

        foreach (var (key, value) in patch)
        {
            texts[key] = value;
        }

        menuLocale[section] = texts;
        return patch.Count;
    }

    /// <summary>
    /// Loads one source. The bilingual edition has files only for sources that show English, so the
    /// other sources fall back to the Korean file.
    /// </summary>
    public static Dictionary<string, string> LoadSource(string directory, string source, bool bilingual)
    {
        var bilingualFile = $"{source}.kr-en.json";
        return bilingual && File.Exists(Path.Combine(directory, bilingualFile))
            ? Load(directory, bilingualFile)
            : Load(directory, $"{source}.kr.json");
    }

    public static Dictionary<string, string> Load(string directory, string fileName)
    {
        var path = Path.Combine(directory, fileName);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"한글 패치 파일을 찾을 수 없습니다: {path}", path);
        }

        using var stream = File.OpenRead(path);
        var patch = JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
        if (patch is null || patch.Count == 0)
        {
            throw new InvalidDataException($"한글 패치 파일이 비어 있습니다: {path}");
        }

        return patch;
    }

    private static bool TryGet<TKey>(
        IDictionary<string, Dictionary<TKey, string>> languages,
        string locale,
        [NotNullWhen(true)] out Dictionary<TKey, string>? texts)
        where TKey : notnull
    {
        return languages.TryGetValue(locale, out texts) && texts is not null;
    }
}
