using SPTarkov.DI.Annotations;

namespace GoLani.KoreanLocalization;

/// <summary>The Korean global texts of this package, read once and shared by both editions.</summary>
[Injectable(InjectionType.Singleton)]
public class PackagedGlobalTexts
{
    private readonly Lazy<Dictionary<string, string>> _korean =
        new(() => LocalePatcher.Load(LocalePatcher.PackagedLocaleDirectory, "global.kr.json"));

    public Dictionary<string, string> Korean => _korean.Value;
}
