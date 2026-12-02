using System.Text.Json;

namespace Kmg.Lumini.LeadGen.Pilot.AppHost;

/// <summary>Writes the AppHost's records of a run into its ignored run directory.</summary>
internal static class RunFiles
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>
    /// Replaces <paramref name="name"/> in the run directory with <paramref name="value"/> as JSON,
    /// through a temporary file, so a reader never sees half of it.
    /// </summary>
    public static void Write<T>(PilotRun run, string name, T value)
    {
        var path = run.FilePath(name);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(value, Options));
        File.Move(temporary, path, overwrite: true);
    }
}
