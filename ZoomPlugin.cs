using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace ZoomMod
{
    [BepInAutoPlugin("com.seunome.zoommod", "Zoom Mod")]
    [BepInProcess("Among Us.exe")]
    public partial class ZoomPlugin : BasePlugin
    {
        public Harmony Harmony { get; } = new(Id);

        public override void Load()
        {
            Harmony.PatchAll();
            Log.LogInfo("Zoom Mod carregado!");
        }
    }
}
