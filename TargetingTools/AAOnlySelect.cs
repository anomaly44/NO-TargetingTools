using BepInEx.Configuration;
using HarmonyLib;

namespace TargetingTools;

// ============================================================
// AA-ONLY TARGET SELECT (hold modifier)
//
// While the modifier is held, HUD target selection (tap and paint) only picks up
// anti-air units and radars. The MFD target filters are not touched, so releasing
// the modifier gives normal selection again.
// ============================================================

internal static class AAOnlySelect
{
    internal const string Section = "1. AA-Only Select (hold)";

    internal static InputBinding Modifier;
    private static ConfigEntry<bool> _includeRadarUnits;
    private static ConfigEntry<bool> _ignoreFriendly;

    // True only while CombatHUD.TargetSelect is running with the modifier held
    internal static bool Filtering;

    internal static void Init(ConfigFile config)
    {
        Modifier = new InputBinding(config, Section, "AA-only select modifier",
            "hold while selecting targets so that only anti-air units and radars are selected");

        _includeRadarUnits = config.Bind(Section, "Include Any Radar Unit", true,
            "Also allow any ground or naval unit that carries a radar, even if it is not in the AA unit list file.");

        _ignoreFriendly = config.Bind(Section, "Ignore Friendly Units", true,
            "While the modifier is held, never select units of your own faction.");
    }

    internal static bool IsAllowed(Unit unit)
    {
        if (unit == null)
            return false;

        if (_ignoreFriendly.Value)
        {
            var hud = SceneSingleton<CombatHUD>.i;
            if (hud != null && hud.aircraft != null && unit.NetworkHQ != null &&
                unit.NetworkHQ == hud.aircraft.NetworkHQ)
                return false;
        }

        if (AAUnitList.Contains(unit))
            return true;

        return _includeRadarUnits.Value && !(unit is Aircraft) && !(unit is Missile) && unit.radar is Radar;
    }
}

[HarmonyPatch(typeof(CombatHUD), "TargetSelect")]
internal static class Patch_CombatHUD_TargetSelect
{
    private static void Prefix()
    {
        AAOnlySelect.Filtering = AAOnlySelect.Modifier != null && AAOnlySelect.Modifier.IsHeld();

        // A few log lines per game start, enough to confirm from the log that the modifier is seen
        if (AAOnlySelect.Filtering && _logged < 5)
        {
            _logged++;
            Plugin.LogInfo("AA-only select: modifier held during target select.");
        }
    }

    private static int _logged;

    // Finalizer so the flag is cleared even if the original throws
    private static void Finalizer()
    {
        AAOnlySelect.Filtering = false;
    }
}

// TargetSelect asks the MFD filter whether each candidate is excluded; add our own exclusion
// on top, only for the duration of that call, without changing the filter state itself.
[HarmonyPatch(typeof(TargetListSelector), nameof(TargetListSelector.CheckExclusions))]
internal static class Patch_TargetListSelector_CheckExclusions
{
    private static void Postfix(Unit u, ref bool __result)
    {
        if (!__result && AAOnlySelect.Filtering && !AAOnlySelect.IsAllowed(u))
            __result = true;
    }
}
