using System.Diagnostics;
using EFT;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Logger = UnityEngine.Logger;

namespace GoLani.KoreanModFix50.Patches;

/// <summary>Shortens the freeze of about two seconds at game start and on every language change.</summary>
/// <remarks>
/// The game adds the texts of the language to its font one by one, and TextMeshPro logs a warning for each empty text.
/// Thousands of Korean texts are empty, also in the official translation, and writing these warnings to the log files
/// takes far longer than adding all other texts.
/// </remarks>
internal static class FontUpdateFreezeFix
{
    private static readonly Stopwatch Duration = new();
    private static LogType? _gameFilter;

    internal static void Enable(Harmony harmony)
    {
        var target = AccessTools.Method(typeof(LocalizationManager), nameof(LocalizationManager.UpdateFonts), [typeof(string)])
            ?? throw new MissingMethodException(nameof(LocalizationManager), nameof(LocalizationManager.UpdateFonts));
        harmony.Patch(
            target,
            prefix: new HarmonyMethod(typeof(FontUpdateFreezeFix), nameof(BeforeUpdateFonts)),
            postfix: new HarmonyMethod(typeof(FontUpdateFreezeFix), nameof(AfterUpdateFonts)));
    }

    private static void BeforeUpdateFonts()
    {
        try
        {
            var logger = GameLogger();

            // Keeps the game's own setting if an earlier font update failed before it was restored.
            _gameFilter ??= logger.filterLogType;

            // Leaves out warnings and messages only; errors and exceptions are still logged.
            logger.filterLogType = LogType.Assert;
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Font warnings could not be paused: {exception}");
        }

        Duration.Restart();
    }

    private static void AfterUpdateFonts()
    {
        var milliseconds = Duration.ElapsedMilliseconds;
        try
        {
            if (_gameFilter is { } filter)
            {
                GameLogger().filterLogType = filter;
                _gameFilter = null;
            }

            Plugin.Logger.LogInfo($"Fonts were updated in {milliseconds} ms.");
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Font warnings could not be resumed: {exception}");
        }
    }

    private static Logger GameLogger() =>
        (Debug.unityLogger as Il2CppObjectBase)?.TryCast<Logger>()
        ?? throw new InvalidOperationException("The game uses an unknown logger.");
}
