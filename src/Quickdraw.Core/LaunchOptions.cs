namespace Quickdraw.Core;

/// <summary>Switches for the smoke test, not shown to users. Other arguments are ignored.</summary>
/// <param name="SelfTest">Start up as usual, then exit at once: 0 when startup worked.</param>
/// <param name="DataDir">Where settings and Pins live instead of %LOCALAPPDATA%\Quickdraw.</param>
public sealed record LaunchOptions(bool SelfTest, string? DataDir)
{
    public static LaunchOptions Parse(IReadOnlyList<string> args)
    {
        var selfTest = false;
        string? dataDir = null;
        for (var i = 0; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--self-test":
                    selfTest = true;
                    break;
                case "--data-dir" when i + 1 < args.Count:
                    dataDir = args[++i];
                    break;
                case "--data-dir":
                    // Falling back to the real folder would let a test run touch the user's settings.
                    throw new ArgumentException("--data-dir needs a folder.", nameof(args));
            }
        }

        return new LaunchOptions(selfTest, dataDir);
    }

    /// <summary>
    /// The self-test's exit code. A missing keyboard hook fails it, except on a CI runner,
    /// which may not allow one; there it is only reported.
    /// </summary>
    public static int SelfTestExitCode(bool keyHookInstalled, bool onCi) => keyHookInstalled || onCi ? 0 : 1;
}
