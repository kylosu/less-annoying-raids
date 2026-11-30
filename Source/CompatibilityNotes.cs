using System.Collections.Generic;
using Verse;

namespace LessAnnoyingRaids;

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
        new("Torann.RimWar", "LessAnnoyingRaids_RimWarNote"),
        new("VanillaStorytellersExpanded.WinstonWave", "LessAnnoyingRaids_WinstonWavesNote"),
    };

    // Log text stays English; the translated note is on the settings page.
    static CompatibilityNotes()
    {
        foreach (Note note in Active())
        {
            Log.Warning("[Less Annoying Raids] " + note.PackageId + " is active; its raids are not governed by the raid switches."); // not translated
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
