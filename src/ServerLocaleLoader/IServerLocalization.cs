namespace GoLani.KoreanLocalization;

/// <summary>The steps of the localization of one SPT version, in the order the server runs them.</summary>
public interface IServerLocalization
{
    /// <summary>Runs before other mods.</summary>
    void ApplyKorean();

    /// <summary>Runs after the server has changed its own texts.</summary>
    void TranslateServerTexts();

    /// <summary>Runs after other mods.</summary>
    void AddBilingualLanguage();
}
