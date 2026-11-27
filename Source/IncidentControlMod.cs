using HarmonyLib;
using Verse;

namespace IncidentControl;

public class IncidentControlMod : Mod
{
    public const string HarmonyId = "kylemhb.incidentcontrol";

    public static IncidentControlSettings Settings { get; private set; }

    public IncidentControlMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<IncidentControlSettings>();
        new Harmony(HarmonyId).PatchAll(typeof(IncidentControlMod).Assembly);
    }

    // The settings window arrives with the first ticket (the incident list), so there is no SettingsCategory yet.
}
