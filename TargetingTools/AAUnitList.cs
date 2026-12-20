using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;

namespace TargetingTools;

/// <summary>
/// Unit names (as shown in game) that count as anti-air / radar for the AA-only select modifier.
/// Stored one name per line in a plain text file in BepInEx/config so it can be edited by hand.
/// </summary>
internal static class AAUnitList
{
    private static readonly string[] Defaults =
    {
        "23mm AAA Emplacement",
        "AeroSentry SPAAG",
        "AFV6 AA",
        "AFV-6 AA",
        "AFV8 Mobile Air Defense",
        "AFV-8 SAM",
        "Argus Class Frigate",
        "Dynamo Class Destroyer",
        "FGA-57 Anvil",
        "Hexhound SAM",
        "HLT CRAM",
        "HLT-CRAM",
        "HLT-HEL",
        "HLT LADS",
        "HLT R9 Launcher",
        "HLT Radar Truck",
        "IRM-S1 Emplacement",
        "LCV25 AA",
        "LCV-25 AA",
        "Linebreaker SAM",
        "Linebreaker SPG",
        "MSV CRAM",
        "MSV LADS",
        "MSV R9 Launcher",
        "MSV R9 Stratolance Launcher",
        "MSV Radar",
        "RAM45 SAM Launcher",
        "Sky Sentry AAA",
        "SLMMR-A3 SAM",
        "SPG-30 Aerosentry",
        "StratoLance R9 Launcher",
        "T9K41 Boltstrike",
        "Type-14 LRAA"
    };

    private static HashSet<string> _names = new(Defaults, StringComparer.OrdinalIgnoreCase);

    internal static bool Contains(Unit unit) =>
        unit != null && !string.IsNullOrEmpty(unit.unitName) && _names.Contains(unit.unitName);

    internal static void Load(string path, ManualLogSource log)
    {
        try
        {
            if (!File.Exists(path))
            {
                var lines = new List<string>
                {
                    "# Targeting Tools - units the AA-only select modifier is allowed to select.",
                    "# One unit name per line, exactly as shown in game. Lines starting with # are ignored.",
                    "# Delete this file to restore the defaults.",
                    ""
                };
                lines.AddRange(Defaults);
                File.WriteAllLines(path, lines);
                return;
            }

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length > 0 && !line.StartsWith("#"))
                    names.Add(line);
            }

            _names = names;
        }
        catch (Exception e)
        {
            log.LogWarning($"Could not read AA unit list '{path}', using defaults: {e.Message}");
        }
    }
}
