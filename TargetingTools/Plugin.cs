using System;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Rewired;

namespace TargetingTools;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "com.anomaly44.targetingtools";
    public const string Name = "Targeting Tools";
    public const string Version = "1.0.1";

    private static ManualLogSource _log;
    private static bool _errorLogged;
    private static bool _devicesLogged;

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
            if (!_devicesLogged && ReInput.isReady)
            {
                _devicesLogged = true;
                LogDevices();
            }

            // A press that was just captured as a new binding must not also trigger an action
            bool captured = AAOnlySelect.Modifier.TickCapture() |
                            TargetMemory.Save.TickCapture() |
                            TargetMemory.Recall.TickCapture();

            TargetMemory.Tick(act: !captured);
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

    // Written once per game start so a "nothing happens" report can be diagnosed from the log
    private static void LogDevices()
    {
        var sb = new StringBuilder("Joysticks seen by the game:");
        var joysticks = ReInput.controllers.Joysticks;
        if (joysticks.Count == 0)
            sb.Append(" none");

        for (int j = 0; j < joysticks.Count; j++)
        {
            Joystick joystick = joysticks[j];
            if (joystick != null)
                sb.Append($" ['{joystick.hardwareName}' / '{joystick.name}', {joystick.buttonCount} buttons]");
        }

        _log.LogInfo(sb.ToString());
        _log.LogInfo(AAOnlySelect.Modifier.Describe());
        _log.LogInfo(TargetMemory.Save.Describe());
        _log.LogInfo(TargetMemory.Recall.Describe());
    }

    internal static void LogInfo(string message) => _log?.LogInfo(message);

    internal static void LogWarning(string message) => _log?.LogWarning(message);

    /// <summary>Short on-screen message while in a mission; always written to the BepInEx log.</summary>
    internal static void Notify(string message)
    {
        _log?.LogInfo(message);

        var ui = SceneSingleton<GameplayUI>.i;
        if (ui != null)
            ui.GameMessage(message);
    }
}
