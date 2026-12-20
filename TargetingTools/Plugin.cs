using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace TargetingTools;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "com.anomaly44.targetingtools";
    public const string Name = "Targeting Tools";
    public const string Version = "1.0.0";

    private static ManualLogSource _log;
    private static bool _errorLogged;

    private void Awake()
    {
        _log = Logger;

        AAOnlySelect.Init(Config);
        TargetMemory.Init(Config);
        AAUnitList.Load(Path.Combine(Paths.ConfigPath, Guid + "_AA_Units.cfg"), Logger);

        new Harmony(Guid).PatchAll();

        _log.LogInfo($"{Name} v{Version} loaded.");
    }

    private void Update()
    {
        try
        {
            // A press that was just captured as a new binding must not also trigger an action
            bool captured = AAOnlySelect.Modifier.TickCapture() |
                            TargetMemory.Save.TickCapture() |
                            TargetMemory.Recall.TickCapture();

            if (!captured)
                TargetMemory.Tick();
        }
        catch (Exception e)
        {
            if (!_errorLogged)
            {
                _errorLogged = true;
                _log.LogError(e);
            }
        }
    }

    /// <summary>Short on-screen message while in a mission; always written to the BepInEx log.</summary>
    internal static void Notify(string message)
    {
        _log?.LogInfo(message);

        var ui = SceneSingleton<GameplayUI>.i;
        if (ui != null)
            ui.GameMessage(message);
    }
}
