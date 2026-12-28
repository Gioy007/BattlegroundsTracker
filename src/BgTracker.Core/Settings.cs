using System.Text.Json;

namespace BgTracker;

/// <summary>Your choices, kept in one JSON file: Hidden holds the names of the panels the overlay leaves out.</summary>
/// <param name="StartWithWindows">On unless you turn it off, also for a file from before there was a choice.</param>
public sealed record Settings(HashSet<string> Hidden, bool StartWithWindows = true)
{
    /// <summary>%LOCALAPPDATA%\BattlegroundsTracker\settings.json.</summary>
    public static readonly string DefaultPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BattlegroundsTracker", "settings.json");

    /// <summary>The saved settings; every panel shown when there are none, or the file can't be read.</summary>
    public static Settings Load(string path)
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), JsonSerializerOptions.Web) is { Hidden: not null } saved ? saved : new([]); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return new([]); }
    }

    /// <summary>These settings with a panel shown or left out.</summary>
    public Settings With(string panel, bool shown) => this with { Hidden = shown ? [.. Hidden.Except([panel])] : [.. Hidden, panel] };

    /// <summary>Saves the settings; when the file can't be written they last until the app closes.</summary>
    public void Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this, JsonSerializerOptions.Web));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
