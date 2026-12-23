namespace Quickdraw.Core;

/// <summary>How the App's name sits in the Hub: on one line, or wrapped between two words onto a second.</summary>
public static class NameLines
{
    /// <summary>
    /// The lines of <paramref name="name"/>, at most two. The first takes as many whole words as fit, or one word when not even that fits.
    /// A line that is still too long is left for the view to end in an ellipsis.
    /// </summary>
    /// <param name="name">The App's name, or what takes its place.</param>
    /// <param name="fits">True when a line is narrow enough for the Hub.</param>
    public static IReadOnlyList<string> Split(string name, Func<string, bool> fits)
    {
        if (fits(name))
            return [name];

        var words = name.Split([' '], StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 2)
            return [name];

        var first = 1;
        while (first < words.Length - 1 && fits(string.Join(" ", words.Take(first + 1))))
            first++;

        return [string.Join(" ", words.Take(first)), string.Join(" ", words.Skip(first))];
    }
}
