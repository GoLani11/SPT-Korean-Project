using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace GoLani.KoreanLocalization;

/// <summary>A text of this mod in both editions.</summary>
public readonly record struct BilingualText(string Korean, string Bilingual);

/// <summary>Dictionary operations shared by the five SPT 5.0 text sources.</summary>
public static class LocalePatcher
{
    public const string KoreanLocaleId = "kr";
    public const string BilingualLocaleId = "kr-en";
    public const string FallbackLocaleId = "en";

    public static string PackagedLocaleDirectory => Path.Combine(
        Path.GetDirectoryName(typeof(LocalePatcher).Assembly.Location)
            ?? throw new InvalidOperationException("모드 폴더를 찾을 수 없습니다."),
        "locale");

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
    /// Copies a finished Korean table and adds English to the texts this mod translated. A text that
    /// another mod changed or added no longer matches our Korean and is copied as it is.
    /// </summary>
    public static void CopyWithEnglish(
        IEnumerable<KeyValuePair<string, string>> korean,
        IDictionary<string, string> target,
        IReadOnlyDictionary<string, BilingualText> patch)
    {
        foreach (var (key, value) in korean)
        {
            target[key] = patch.TryGetValue(key, out var text) && text.Korean == value ? text.Bilingual : value;
        }
    }

    /// <summary>Lets the bilingual edition use the Korean table of a block whose texts show no English.</summary>
    public static void ShareKorean<TKey>(IDictionary<string, Dictionary<TKey, string>>? languages)
        where TKey : notnull
    {
        if (languages is not null && TryGet(languages, KoreanLocaleId, out var korean))
        {
            languages.TryAdd(BilingualLocaleId, korean);
        }
    }

    /// <summary>Adds the bilingual table of a block. A table supplied by another mod stays untouched.</summary>
    public static void AddBilingual(
        IDictionary<string, Dictionary<string, string>>? languages,
        IReadOnlyDictionary<string, BilingualText> patch)
    {
        if (languages is null || languages.ContainsKey(BilingualLocaleId)
            || !TryGet(languages, KoreanLocaleId, out var korean))
        {
            return;
        }

        var bilingual = new Dictionary<string, string>(korean.Count);
        CopyWithEnglish(korean, bilingual, patch);
        languages[BilingualLocaleId] = bilingual;
    }

    /// <summary>Lists the bilingual edition right after Korean in the game's language menu.</summary>
    public static void InsertBilingualLanguage(IDictionary<string, string> languages, string name)
    {
        languages.Remove(BilingualLocaleId);
        var entries = languages.ToArray();
        languages.Clear();
        foreach (var (id, value) in entries)
        {
            languages[id] = value;
            if (id == KoreanLocaleId)
            {
                languages[BilingualLocaleId] = name;
            }
        }

        languages.TryAdd(BilingualLocaleId, name);
    }

    /// <summary>
    /// Loads the texts that differ between the editions. The server keeps the global locale
    /// case-insensitively, so the last of two keys that differ only by case wins here as well.
    /// </summary>
    public static Dictionary<string, BilingualText> LoadBilingual(string directory, string source)
    {
        var korean = Load(directory, $"{source}.kr.json");
        var texts = new Dictionary<string, BilingualText>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, bilingual) in Load(directory, $"{source}.kr-en.json"))
        {
            if (!korean.TryGetValue(key, out var value))
            {
                throw new InvalidDataException($"한영 병기 파일에만 있는 항목입니다: {source} {key}");
            }

            texts[key] = new BilingualText(value, bilingual);
        }

        return texts;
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
