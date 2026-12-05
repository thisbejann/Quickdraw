using System.IO;
using System.Reflection;
using System.Security;
using Microsoft.Win32;

namespace Quickdraw.App;

/// <summary>The current user's Run entry, which starts this copy of Quickdraw at sign-in.</summary>
static class StartupEntry
{
    const string Name = "Quickdraw";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>Where Task Manager and Settings mark a Run entry as disabled.</summary>
    const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    static string Command => $"\"{Assembly.GetExecutingAssembly().Location}\"";

    /// <summary>True when Windows will start this copy; an entry for another path, or a disabled one, doesn't count.</summary>
    public static bool IsOn()
    {
        try
        {
            using var run = Registry.CurrentUser.OpenSubKey(RunKey);
            using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey);
            return !IsDisabled(approved, Name)
                && run?.GetValue(Name) is string command
                && command.Equals(Command, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
        {
            return false;
        }
    }

    /// <summary>
    /// Replaces a Run entry left by the app under <paramref name="formerName"/> with this copy's,
    /// so "Start with Windows" survives the rename. A disabled old entry is just removed.
    /// </summary>
    public static void AdoptFormer(string formerName)
    {
        try
        {
            using var run = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (run?.GetValue(formerName) is null)
                return;

            using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey, writable: true);
            if (!IsDisabled(approved, formerName))
            {
                Set(true);
                if (!IsOn())
                    return;
            }

            run.DeleteValue(formerName, throwOnMissingValue: false);
            approved?.DeleteValue(formerName, throwOnMissingValue: false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
        {
            // The old entry stays; the next start tries again.
        }
    }

    /// <summary>An odd first byte under StartupApproved means the user disabled that Run entry.</summary>
    static bool IsDisabled(RegistryKey? approved, string name) =>
        approved?.GetValue(name) is byte[] { Length: > 0 } state && (state[0] & 1) != 0;

    public static void Set(bool on)
    {
        try
        {
            using var run = Registry.CurrentUser.CreateSubKey(RunKey);
            if (on)
                run.SetValue(Name, Command);
            else
                run.DeleteValue(Name, throwOnMissingValue: false);

            using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey, writable: true);
            approved?.DeleteValue(Name, throwOnMissingValue: false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
        {
            // The menu reads the registry again when it opens, so it shows that nothing changed.
        }
    }
}
