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
    public const string Version = "2.4.7";

    private readonly Harmony _harmony = new(Id);

    internal static ManualLogSource Logger { get; private set; } = null!;

    public override void Load()
    {
        Logger = Log;
        Enable(nameof(FontUpdateFreezeFix), FontUpdateFreezeFix.Enable, "게임을 시작하거나 언어를 바꿀 때 멈추는 시간을 줄입니다.");
        Enable(nameof(KoreanBoldFontFix), KoreanBoldFontFix.Enable, "굵은 한글의 두께를 고르게 합니다.");
        Enable(nameof(KoreanLineHeightFix), KoreanLineHeightFix.Enable, "한글 줄 높이를 영문에 맞춰 낮은 칸에서도 글자가 보이게 합니다. 이름과 문구를 칸에 맞추는 다른 설정도 이 높이에 맞춰져 있습니다.");
        Enable(nameof(ButtonEllipsisFix), ButtonEllipsisFix.Enable, "플리마켓 구매 버튼처럼 \"…\"로 줄어드는 버튼의 글자를 모두 보여 줍니다.");
        Enable(nameof(GesturePhraseFix), GesturePhraseFix.Enable, "음성 명령 메뉴의 긴 문구를 칸에 맞춰 줄입니다.");
        Enable(nameof(PrestigeRewardTitleFix), PrestigeRewardTitleFix.Enable, "프레스티지 보상 카드의 긴 이름을 칸에 맞춰 줄입니다.");
        Enable(nameof(BilingualItemNameFix), BilingualItemNameFix.Enable, "한영 병기의 두 줄 아이템 이름이 들어갈 자리를 만듭니다.");
        Enable(nameof(ItemShortNameFix), ItemShortNameFix.Enable, "인벤토리 칸과 컨테이너 창의 긴 이름을 칸에 맞춥니다.");
    }

    // A failed fix must not stop the others or the game. A player can turn off one that gets in the way of another mod.
    private void Enable(string name, Action<Harmony> enable, string description)
    {
        try
        {
            if (!Config.Bind("Fixes", name, true, $"{description} 바꾼 뒤 게임을 다시 시작하세요.").Value)
            {
                Log.LogInfo($"Turned off: {name}");
                return;
            }

            enable(_harmony);
            Log.LogInfo($"Enabled: {name}");
        }
        catch (Exception exception)
        {
            Log.LogError($"Failed: {name}\n{exception}");
        }
    }
}
