using SPTarkov.Server.Core.Models.Spt.Mod;

namespace GoLani.KoreanLocalization;

public record ModMetadata : IModMetadata
{
    // The Forge accepts a release only if the server mod and the client plugin use the GUID registered there.
    public string ModGuid { get; init; } = "com.golani.koreanpatchfix";
    public string Name { get; init; } = "SPT Korean Localization";
    public string Author { get; init; } = "Golani";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("3.0.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new(">=4.1.0 <5.1.0");
    public bool HasPrepatcher { get; init; }
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
}
