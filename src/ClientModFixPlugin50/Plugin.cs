using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using GoLani.KoreanModFix50.Patches;
using HarmonyLib;

namespace GoLani.KoreanModFix50;

[BepInPlugin(Id, "Korean Patch Fix for SPT 5.0", Version)]
[BepInProcess("EscapeFromTarkov.exe")]
public sealed class Plugin : BasePlugin
{
    public const string Id = "com.GoLani.koreanpatchfix";
    public const string Version = "2.4.6";

    internal static ManualLogSource Logger { get; private set; } = null!;

    public override void Load()
    {
        Logger = Log;
        var harmony = new Harmony(Id);
        Enable(nameof(FontUpdateFreezeFix), () => FontUpdateFreezeFix.Enable(harmony));
        Enable(nameof(KoreanBoldFontFix), () => KoreanBoldFontFix.Enable(harmony));
        Enable(nameof(HiddenLineFix), () => HiddenLineFix.Enable(harmony));
        Enable(nameof(ButtonEllipsisFix), () => ButtonEllipsisFix.Enable(harmony));
        Enable(nameof(GesturePhraseFix), () => GesturePhraseFix.Enable(harmony));
        Enable(nameof(PrestigeRewardTitleFix), () => PrestigeRewardTitleFix.Enable(harmony));
        Enable(nameof(BilingualItemNameFix), () => BilingualItemNameFix.Enable(harmony));
        Enable(nameof(ItemShortNameFix), () => ItemShortNameFix.Enable(harmony));
    }

    // A failed fix must not stop the others or the game.
    private void Enable(string name, Action enable)
    {
        try
        {
            enable();
            Log.LogInfo($"Enabled: {name}");
        }
        catch (Exception exception)
        {
            Log.LogError($"Failed: {name}\n{exception}");
        }
    }
}
