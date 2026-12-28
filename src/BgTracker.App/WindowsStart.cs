using Microsoft.Win32;

namespace BgTracker;

/// <summary>Has Windows start the tracker when you sign in, or not. The uninstaller takes the entry away (installer.iss).</summary>
static class WindowsStart
{
    /// <summary>Called at every start too, so that your choice holds whatever became of the entry.</summary>
    public static void Set(bool on)
    {
        // An entry for a copy run from the source folder would take the installed one's place.
        if (!Updater.Installed) return;
        using var run = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        if (on) run.SetValue("Battlegrounds Tracker", $"\"{Environment.ProcessPath}\"");
        else run.DeleteValue("Battlegrounds Tracker", throwOnMissingValue: false);
    }
}
