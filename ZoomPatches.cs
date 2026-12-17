using HarmonyLib;

namespace ZoomMod
{
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    internal static class HudManagerUpdatePatch
    {
        public static void Postfix() => ZoomState.Tick();
    }

    // Garante o reset quando a reunião começa
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    internal static class MeetingStartPatch
    {
        public static void Prefix() => ZoomState.ResetAll();
    }

    // Garante o reset quando o jogador entra no duto
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer))]
    internal static class MurderPatch
    {
        public static void Postfix() => ZoomState.ResetAll();
    }
}
