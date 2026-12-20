using System.Collections.Generic;
using BepInEx.Configuration;

namespace TargetingTools;

// ============================================================
// SAVE / RECALL TARGET SELECTION
//
// "Save" remembers the units currently selected. "Recall" selects them again later,
// skipping any that have been destroyed or that your faction no longer has on record.
// ============================================================

internal static class TargetMemory
{
    internal const string SaveSection = "2. Save Targets";
    internal const string RecallSection = "3. Recall Targets";

    internal static InputBinding Save;
    internal static InputBinding Recall;
    private static ConfigEntry<bool> _recallAdds;

    // In target-list order (index 0 = primary target). Unit references die with the mission,
    // so a saved selection never leaks into the next mission.
    private static readonly List<Unit> Saved = new();

    internal static void Init(ConfigFile config)
    {
        Save = new InputBinding(config, SaveSection, "Save targets", "save the current target selection");
        Recall = new InputBinding(config, RecallSection, "Recall targets", "select the saved targets again");

        _recallAdds = config.Bind(RecallSection, "Add To Current Selection", false,
            "Off: recalling replaces whatever is selected. On: the saved targets are added to the current selection.");
    }

    internal static void Tick(bool act)
    {
        // Both are polled every frame so their press detection stays in step
        bool save = Save.WasPressed();
        bool recall = Recall.WasPressed();

        if (!act)
            return;

        if (save)
            DoSave();
        else if (recall)
            DoRecall();
    }

    private static bool TryGetHud(string action, out CombatHUD hud)
    {
        hud = SceneSingleton<CombatHUD>.i;

        string problem =
            hud == null ? "no HUD (not in a mission)" :
            hud.aircraft == null ? "you are not in an aircraft" :
            hud.aircraft.disabled ? "your aircraft is destroyed" :
            hud.aircraft.weaponManager == null ? "aircraft has no weapon manager" :
            hud.targetList == null ? "no target list" : null;

        if (problem == null)
            return true;

        Plugin.Notify($"{action} ignored: {problem}");
        return false;
    }

    private static void DoSave()
    {
        if (!TryGetHud("Save", out var hud))
            return;

        if (hud.targetList.Count == 0)
        {
            Plugin.Notify("No targets selected - saved selection unchanged");
            return;
        }

        Saved.Clear();
        foreach (Unit unit in hud.targetList)
        {
            if (unit != null)
                Saved.Add(unit);
        }

        Plugin.Notify($"Saved {Count(Saved.Count)}");
    }

    private static void DoRecall()
    {
        if (!TryGetHud("Recall", out var hud))
            return;

        if (Saved.Count == 0)
        {
            Plugin.Notify("No saved targets");
            return;
        }

        Aircraft aircraft = hud.aircraft;
        FactionHQ hq = aircraft.NetworkHQ;

        if (!_recallAdds.Value)
            hud.DeselectAll();

        List<Unit> targets = hud.targetList;
        int restored = 0;

        foreach (Unit unit in Saved)
        {
            if (!IsStillSelectable(unit, aircraft, hq) || targets.Contains(unit))
                continue;

            // Same steps the game takes when you select a unit on the HUD,
            // but appended so the saved order (primary target first) is kept.
            targets.Add(unit);

            if (hud.markerLookup.TryGetValue(unit, out var marker) && marker != null)
                marker.SelectMarker();
            else if (SceneSingleton<DynamicMap>.i != null)
                SceneSingleton<DynamicMap>.i.SelectIcon(unit);

            restored++;
        }

        if (restored > 0)
        {
            SoundManager.PlayInterfaceOneShot(hud.selectSound);
            aircraft.weaponManager.TargetListChanged();
        }

        Plugin.Notify(restored == Saved.Count
            ? $"Recalled {Count(restored)}"
            : $"Recalled {restored} of {Count(Saved.Count)}");
    }

    // Only units the game would let you select right now: alive, and either friendly or
    // still in your faction's tracking database. Recall never reveals anything new.
    private static bool IsStillSelectable(Unit unit, Aircraft aircraft, FactionHQ hq)
    {
        if (unit == null || unit.disabled || unit == aircraft)
            return false;

        if (hq == null)
            return true;

        return unit.NetworkHQ == hq || hq.trackingDatabase.ContainsKey(unit.persistentID);
    }

    private static string Count(int n) => n == 1 ? "1 target" : $"{n} targets";
}
