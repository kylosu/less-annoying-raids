using System.Collections.Generic;
using Verse;

namespace IncidentControl;

// Mods whose raids these switches don't govern. Each gets a note on the settings page and one warning at startup.
[StaticConstructorOnStartup]
public static class CompatibilityNotes
{
    public readonly struct Note
    {
        public readonly string PackageId;
        public readonly string TextKey;

        public Note(string packageId, string textKey)
        {
            PackageId = packageId;
            TextKey = textKey;
        }
    }

    private static readonly Note[] Notes =
    {
        new("Torann.RimWar", "IncidentControl_RimWarNote"),
        new("VanillaStorytellersExpanded.WinstonWave", "IncidentControl_WinstonWavesNote"),
    };

    // Runs once language data is loaded, unlike the Mod constructor, so the warning can use the translated note.
    static CompatibilityNotes()
    {
        foreach (Note note in Active())
        {
            Log.Warning("[Incident Control] " + note.TextKey.Translate());
        }
    }

    public static IEnumerable<Note> Active()
    {
        foreach (Note note in Notes)
        {
            if (ModsConfig.IsActive(note.PackageId))
            {
                yield return note;
            }
        }
    }
}
