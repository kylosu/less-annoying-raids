using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using RimWorldDevTests;
using Verse;

namespace LessAnnoyingRaids.DevTests;

public sealed class ModHarness : HarnessSettings
{
    public override string DisplayName => "Less Annoying Raids";
    public override string ArgPrefix => "lar";
    public override string PackageId => "kylemhb.lessannoyingraids";
    public override Type ProductionType => typeof(LessAnnoyingRaidsMod);
    public override string EvidenceFolder => "LessAnnoyingRaidsTests";
    // Every line the mod logs starts with this; the display name alone would also match the runner's own "[Less Annoying Raids tests]".
    public override string ErrorMarker => "[Less Annoying Raids]";
    public override bool FailOnModErrors => true;
    // Keep equal to deploy.ps1's folders and devtests.json's runtimeFolders.
    public override string[] RuntimeFolders => new[] { "About", "1.6", "1.7", "Languages" };
    public override string[] RuntimeFiles => new[] { "LoadFolders.xml" };
    public override int DefaultMapSize => 100;

    public override IEnumerable<Batch> CreateBatches() => new Batch[] { new SwitchesBatch(), new DarknessBatch(), new PerfCasesBatch(), new CompatBatch(), new ShowcaseBatch() };

    public override IEnumerable<string> RunAll => new[] { "lessannoyingraids-switches", "lessannoyingraids-darkness", "lessannoyingraids-compat", "lessannoyingraids-perf" };

    // Everything below is process-wide state a batch changes and must hand back, even when it ends early.
    private static bool[] savedSwitches;
    private static bool? savedDevMode;
    private static readonly List<(FactionDef def, List<PawnsArrivalModeDef> whitelist)> savedWhitelists = new();
    private static readonly List<Harmony> doubles = new();
    private static MapParent orbitParent;
    public static bool SettingsFileTouched;

    public static LessAnnoyingRaidsSettings Settings => LessAnnoyingRaidsMod.Settings;

    public static bool[] ReadSwitches(LessAnnoyingRaidsSettings s) => new[]
        { s.blockDropPods, s.blockDropPodsInBase, s.blockSieges, s.blockSappers, s.blockBreachRaids, s.blockMechClusters, s.darknessRule };

    public static void WriteSwitches(LessAnnoyingRaidsSettings s, bool[] v)
    {
        s.blockDropPods = v[0]; s.blockDropPodsInBase = v[1]; s.blockSieges = v[2]; s.blockSappers = v[3];
        s.blockBreachRaids = v[4]; s.blockMechClusters = v[5]; s.darknessRule = v[6];
    }

    /// <summary>Remembers the player's switches once per batch; the batch end writes them back.</summary>
    public static void SaveSettings() => savedSwitches ??= ReadSwitches(Settings);

    /// <summary>Every switch off (vanilla), then the given ones on.</summary>
    public static void Switches(Action<LessAnnoyingRaidsSettings> on = null)
    {
        SaveSettings();
        WriteSwitches(Settings, new bool[7]);
        on?.Invoke(Settings);
    }

    public static void SetDevMode(bool value)
    {
        savedDevMode ??= Prefs.DevMode;
        Prefs.DevMode = value;
    }

    public static void RestrictArrivalModes(FactionDef def, List<PawnsArrivalModeDef> whitelist)
    {
        savedWhitelists.Add((def, def.arrivalModeWhitelist));
        def.arrivalModeWhitelist = whitelist;
    }

    public static Harmony NewDouble(string suffix)
    {
        var harmony = new Harmony("kylemhb.lessannoyingraids.devtests." + suffix);
        doubles.Add(harmony);
        return harmony;
    }

    public static void RemoveDoubles()
    {
        foreach (var harmony in doubles) harmony.UnpatchAll(harmony.Id);
        doubles.Clear();
    }

    public static void TrackOrbit(MapParent parent) => orbitParent = parent;

    public static void RemoveOrbit()
    {
        if (orbitParent == null) return;
        var parent = orbitParent;
        orbitParent = null;
        if (parent.HasMap && Current.Game != null) Current.Game.DeinitAndRemoveMap(parent.Map, notifyPlayer: false);
        if (parent.Spawned) Find.WorldObjects.Remove(parent);
    }

    public override void OnBatchEnd()
    {
        RemoveDoubles();
        if (Current.Game != null) RemoveOrbit();
        foreach (var (def, whitelist) in savedWhitelists) def.arrivalModeWhitelist = whitelist;
        savedWhitelists.Clear();
        if (savedDevMode.HasValue) Prefs.DevMode = savedDevMode.Value;
        savedDevMode = null;
        if (savedSwitches != null) WriteSwitches(Settings, savedSwitches);
        savedSwitches = null;
        // A case that wrote the settings file (the test game's own, never the player's) puts the original values back in it.
        if (SettingsFileTouched) LoadedModManager.GetMod<LessAnnoyingRaidsMod>()?.WriteSettings();
        SettingsFileTouched = false;
        RaidFallback.Clear();
        RaidKit.Forget();
    }
}
