using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace ILL_FolderBrowser;

[BepInProcess("AmanatsuLocation")]
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BasePlugin
{
    internal static new BepInEx.Logging.ManualLogSource Log;

    public override void Load()
    {
        Log = base.Log;
        var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        FolderBrowserCore.Init(harmony, Config, Log, Paths.GameRootPath, this);
        Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} loaded.");
    }
}
