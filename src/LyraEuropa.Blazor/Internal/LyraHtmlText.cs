using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Reads sanitised editor HTML as a document: its plain text, its word and character counts, and a
/// standalone HTML file of it.
/// </summary>
internal static class LyraHtmlText
{
    private static readonly HtmlParser Parser = new();

    private static readonly HashSet<string> SeparatedBlocks = new(StringComparer.OrdinalIgnoreCase)
    {
        "p", "div", "h1", "h2", "h3", "h4", "h5", "h6", "blockquote", "pre", "ul", "ol", "table"
    };

    /// <summary>
    /// What the value looks like as plain text: blocks separated by a blank line, list items one per
    /// line with a dash or their number, table cells separated by tabs. The value is read through the
    /// allow-list widened by <paramref name="policy"/>, unless <paramref name="isSanitized"/> says the caller
    /// already sanitised it with that same policy, in which case it is read as it stands.
    /// </summary>
    internal static string ToPlainText(string? html, LyraHtmlSanitizerPolicy? policy = null, bool isSanitized = false)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        AppendChildren(Body(html, policy, isSanitized), builder, preformatted: false);
        return ExtraBlankLines.Replace(builder.ToString().Replace("\r", string.Empty, StringComparison.Ordinal), "\n\n")
            .Trim('\n', ' ', '\t');
    }

    /// <summary>Words (runs of characters holding a letter or a digit) and characters, spaces included, line breaks excluded.</summary>
    internal static (int Words, int Characters) Count(string? html, LyraHtmlSanitizerPolicy? policy = null, bool isSanitized = false)
    {
        var text = ToPlainText(html, policy, isSanitized);
        var words = WordSeparators.Split(text).Count(token => token.Any(char.IsLetterOrDigit));
        var characters = text.Count(character => character is not '\n' and not '\r');
        return (words, characters);
    }

    /// <summary>
    /// A complete HTML file of the value. The alignment and size classes, which only mean something
    /// next to the package stylesheet, become the equivalent declarations on the elements, so the
    /// file reads the same in any browser or word processor. The file is handed to the user, never
    /// rendered in the page, so the strict CSP of the page does not apply to it.
    /// </summary>
    internal static string ToStandaloneDocument(string? html, string title, string language, LyraHtmlSanitizerPolicy? policy = null, bool isSanitized = false)
    {
        var body = Body(html, policy, isSanitized);
        foreach (var element in body.QuerySelectorAll("[class]").ToArray())
        {
            var declarations = element.ClassList.Select(Declaration).Where(value => value is not null).ToArray();
            element.RemoveAttribute("class");
            if (declarations.Length > 0)
            {
                element.SetAttribute("style", string.Join("; ", declarations));
            }
        }

        return $"""
            <!DOCTYPE html>
            <html lang="{WebUtility.HtmlEncode(language)}">
            <head>
            <meta charset="utf-8">
            <title>{WebUtility.HtmlEncode(title)}</title>
            </head>
            <body>
            {body.InnerHtml}
            </body>
            </html>

            """;
    }

    /// <summary>The text of the first level-one heading, if the document has one.</summary>
    internal static string? FirstHeading(string? html, LyraHtmlSanitizerPolicy? policy = null, bool isSanitized = false)
    {
        var heading = string.IsNullOrWhiteSpace(html) ? null : Body(html, policy, isSanitized).QuerySelector("h1")?.TextContent.Trim();
        return string.IsNullOrEmpty(heading) ? null : heading;
    }

    private static IElement Body(string? html, LyraHtmlSanitizerPolicy? policy, bool isSanitized) =>
        Parser.ParseDocument("<!DOCTYPE html><html><body>" + (isSanitized ? html : LyraHtmlSanitizer.Sanitize(html, policy)) + "</body></html>").Body!;

    private static string? Declaration(string className) => className switch
    {
        "lyra-align-center" => "text-align: center",
        "lyra-align-end" => "text-align: end",
        "lyra-align-justify" => "text-align: justify",
        "lyra-font-size-small" => "font-size: 0.85em",
        "lyra-font-size-normal" => "font-size: 1em",
        "lyra-font-size-large" => "font-size: 1.3em",
        "lyra-font-size-xlarge" => "font-size: 1.7em",
        _ => null
    };

    private static void AppendChildren(IElement parent, StringBuilder builder, bool preformatted)
    {
        var ordinal = 0;
        foreach (var child in parent.ChildNodes)
        {
            if (child is IText text)
            {
                builder.Append(preformatted ? text.Data : Whitespace.Replace(text.Data, " "));
            }
            else if (child is IElement element)
            {
                if (element.LocalName == "li")
                {
                    ordinal++;
                }

                AppendElement(parent, element, ordinal, builder, preformatted);
            }
        }
    }

    private static void AppendElement(IElement parent, IElement element, int ordinal, StringBuilder builder, bool preformatted)
    {
        var name = element.LocalName;
        switch (name)
        {
            case "br":
                builder.Append('\n');
                break;
            case "hr":
                builder.Append("\n\n----\n\n");
                break;
            case "li":
                builder.Append('\n');
                builder.Append(string.Equals(parent.LocalName, "ol", StringComparison.Ordinal)
                    ? $"{ordinal.ToString(CultureInfo.InvariantCulture)}. "
                    : "- ");
                AppendChildren(element, builder, preformatted);
                break;
            case "tr":
                builder.Append('\n');
                AppendCells(element, builder, preformatted);
                break;
            default:
                var separated = SeparatedBlocks.Contains(name);
                if (separated)
                {
                    builder.Append("\n\n");
                }

                AppendChildren(element, builder, preformatted || name == "pre");
                if (separated)
                {
                    builder.Append("\n\n");
                }

                break;
        }
    }

    /// <summary>The cells of a table row, one tab apart, each flattened to a single line.</summary>
    private static void AppendCells(IElement row, StringBuilder builder, bool preformatted)
    {
        var cells = row.Children.Where(cell => cell.LocalName is "td" or "th").ToArray();
        for (var index = 0; index < cells.Length; index++)
        {
            if (index > 0)
            {
                builder.Append('\t');
            }

            var cell = new StringBuilder();
            AppendChildren(cells[index], cell, preformatted);
            builder.Append(Whitespace.Replace(cell.ToString(), " ").Trim());
        }
    }

    private static readonly Regex ExtraBlankLines = new("\\n{3,}");

    private static readonly Regex WordSeparators = new("\\s+");

    private static readonly Regex Whitespace = new("[ \\t\\r\\n\\f]+");
}
