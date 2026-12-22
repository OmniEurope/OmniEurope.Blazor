using System.Text;

namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>A line of the journal as text: to copy, and to propose a rule.</summary>
internal static class JournalLineText
{
    /// <summary>The message, then the exception after a blank line.</summary>
    internal static string Plain(LyraJournalEntry entry) =>
        entry.Exception is null ? entry.Message : $"{entry.Message}\n\n{entry.Exception}";

    /// <summary>The line as Markdown: a heading of facts, the message and the exception in code blocks.</summary>
    internal static string Markdown(LyraJournalEntry entry, string level, string timestamp)
    {
        var text = new StringBuilder()
            .Append("**").Append(level).Append("** ").Append(timestamp);
        if (entry.Category is not null)
        {
            text.Append(" `").Append(entry.Category).Append('`');
        }

        text.Append("\n\n").Append(Fenced(entry.Message));
        if (entry.Exception is not null)
        {
            text.Append("\n\n").Append(Fenced(entry.Exception));
        }

        return text.Append('\n').ToString();
    }

    /// <summary>
    /// What the lines like this one have in common: the message up to its first colon, the whole message when it
    /// has none, never longer than a rule may be.
    /// </summary>
    internal static string SuggestPattern(string message, int maxLength)
    {
        var colon = message.IndexOf(':', StringComparison.Ordinal);
        var kind = (colon > 0 ? message[..colon] : message).Trim();
        return Cut(kind, maxLength);
    }

    /// <summary>The start of a text, at most <paramref name="maxLength"/> long, never cut in the middle of a character written on two.</summary>
    internal static string Cut(string text, int maxLength)
    {
        if (text.Length <= maxLength)
        {
            return text;
        }

        return text[..(maxLength > 0 && char.IsHighSurrogate(text[maxLength - 1]) ? maxLength - 1 : maxLength)];
    }

    // A fence longer than any run of backticks in the text: the text never closes its own block.
    private static string Fenced(string text)
    {
        var fence = "```";
        while (text.Contains(fence, StringComparison.Ordinal))
        {
            fence += "`";
        }

        return $"{fence}text\n{text}\n{fence}";
    }
}
