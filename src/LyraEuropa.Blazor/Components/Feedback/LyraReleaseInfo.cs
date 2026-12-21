using System.Text;
using System.Text.Json;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The release notes document of an application: its human-readable changelog, and, when a server fills them, the
/// running version and the moment it was deployed. One JSON format, read and written here:
/// <code>
/// {
///   "version": "2.4.0",                        // optional: the running version
///   "deployedAt": "2026-12-19T10:42:00Z",      // optional: ISO 8601, when it was deployed
///   "entries": [                               // newest first
///     { "version": "2.4.0", "date": "2026-12-19", "title": "Exports plus rapides",
///       "changes": [ "L'export Excel d'un grand tableau prend deux fois moins de temps." ] }
///   ]
/// }
/// </code>
/// An application ships the document as a static file beside its pages (<c>wwwroot/release-notes.json</c>, entries
/// only), or a server answers it with <see cref="ToJson"/>, filling the version and the deployment moment; either way
/// it is served with <see cref="CacheControl"/> so a browser never keeps an old copy.
/// </summary>
/// <param name="Version">The running version, or null when the document does not say.</param>
/// <param name="DeployedAt">When the running version was deployed, or null when the document does not say.</param>
/// <param name="Entries">The release notes, newest first; may be empty.</param>
public sealed record LyraReleaseInfo(string? Version, DateTimeOffset? DeployedAt, IReadOnlyList<LyraReleaseNote> Entries)
{
    /// <summary>The <c>Cache-Control</c> value a host answers the document with: never kept, always asked again.</summary>
    public const string CacheControl = "no-store";

    /// <summary>The media type of the document.</summary>
    public const string ContentType = "application/json; charset=utf-8";

    /// <summary>
    /// Reads a release notes document. A missing <c>entries</c> is an empty list; an entry needs a non-blank
    /// <c>version</c> and at least one non-blank change, and its optional <c>date</c> is <c>yyyy-MM-dd</c>.
    /// </summary>
    /// <param name="json">The document; must not be null.</param>
    /// <returns>The document read.</returns>
    /// <exception cref="FormatException">The text is not a release notes document; the message says where.</exception>
    public static LyraReleaseInfo Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException exception)
        {
            throw new FormatException("The release notes are not valid JSON: " + exception.Message, exception);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new FormatException("The release notes must be a JSON object.");
            }

            var version = OptionalString(root, "version", "the document");
            var deployedAt = OptionalString(root, "deployedAt", "the document") is { } moment
                ? ParseMoment(moment)
                : (DateTimeOffset?)null;
            List<LyraReleaseNote> entries = [];
            if (root.TryGetProperty("entries", out var list) && list.ValueKind != JsonValueKind.Null)
            {
                if (list.ValueKind != JsonValueKind.Array)
                {
                    throw new FormatException("'entries' must be an array.");
                }

                var index = 0;
                foreach (var entry in list.EnumerateArray())
                {
                    entries.Add(ParseEntry(entry, index++));
                }
            }

            return new LyraReleaseInfo(version, deployedAt, entries);
        }
    }

    /// <summary>
    /// Writes the document in the format <see cref="Parse"/> reads: the version and the deployment moment when they
    /// are known, then every entry. What a server answers on its release notes address.
    /// </summary>
    /// <returns>The JSON document, indented.</returns>
    public string ToJson()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            if (!string.IsNullOrWhiteSpace(Version))
            {
                writer.WriteString("version", Version);
            }

            if (DeployedAt is { } deployedAt)
            {
                writer.WriteString("deployedAt", deployedAt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));
            }

            writer.WriteStartArray("entries");
            foreach (var entry in Entries)
            {
                WriteEntry(writer, entry);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>
    /// The entries a reader has not seen yet: those listed before the entry of <paramref name="seenVersion"/>, the
    /// version the reader last used. When that version is not in the notes (older than the oldest entry, or never
    /// written), only the newest entry, so a long history is not thrown at the reader.
    /// </summary>
    /// <param name="seenVersion">
    /// The version the reader last used; null or blank gives the newest entry only. Build metadata (<c>+abc123</c>) is
    /// ignored on both sides, so <c>2.3.0+abc123</c> matches the entry <c>2.3.0</c>.
    /// </param>
    /// <returns>The unseen entries, newest first; empty when the notes are empty or the newest is the one seen.</returns>
    public IReadOnlyList<LyraReleaseNote> EntriesSince(string? seenVersion)
    {
        var seen = string.IsNullOrWhiteSpace(seenVersion)
            ? -1
            : Entries.ToList().FindIndex(entry => SameVersion(entry.Version, seenVersion));
        return seen >= 0 ? [.. Entries.Take(seen)] : [.. Entries.Take(1)];
    }

    /// <summary>Whether two versions are the same release, build metadata (<c>+abc123</c>) and case ignored.</summary>
    /// <param name="left">One version; may be null.</param>
    /// <param name="right">The other; may be null.</param>
    /// <returns>True when both name the same release; false when either is null or blank.</returns>
    public static bool SameVersion(string? left, string? right) =>
        !string.IsNullOrWhiteSpace(left) && !string.IsNullOrWhiteSpace(right)
        && string.Equals(Release(left), Release(right), StringComparison.OrdinalIgnoreCase);

    private static string Release(string version)
    {
        var trimmed = version.Trim();
        var plus = trimmed.IndexOf('+', StringComparison.Ordinal);
        return plus < 0 ? trimmed : trimmed[..plus];
    }

    private static LyraReleaseNote ParseEntry(JsonElement entry, int index)
    {
        var where = $"entry {index + 1}";
        if (entry.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException($"The release notes {where} must be a JSON object.");
        }

        var version = OptionalString(entry, "version", where)
            ?? throw new FormatException($"The release notes {where} has no 'version'.");
        DateOnly? date = OptionalString(entry, "date", where) is { } day
            ? DateOnly.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                ? parsed
                : throw new FormatException($"The 'date' of release notes {where} ('{day}') is not yyyy-MM-dd.")
            : null;
        var title = OptionalString(entry, "title", where);
        if (!entry.TryGetProperty("changes", out var changes) || changes.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException($"The release notes {where} ({version}) needs a 'changes' array.");
        }

        List<string> lines = [];
        foreach (var change in changes.EnumerateArray())
        {
            if (change.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(change.GetString()))
            {
                throw new FormatException($"Every change of release notes {where} ({version}) must be a non-blank string.");
            }

            lines.Add(change.GetString()!.Trim());
        }

        return lines.Count == 0
            ? throw new FormatException($"The release notes {where} ({version}) lists no change.")
            : new LyraReleaseNote(version, date, title, lines);
    }

    private static string? OptionalString(JsonElement owner, string name, string where)
    {
        if (!owner.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw new FormatException($"'{name}' of {where} must be a string.");
        }

        var text = value.GetString()!.Trim();
        return text.Length == 0 ? null : text;
    }

    private static DateTimeOffset ParseMoment(string moment) =>
        DateTimeOffset.TryParse(moment, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed
            : throw new FormatException($"'deployedAt' ('{moment}') is not an ISO 8601 moment.");

    private static void WriteEntry(Utf8JsonWriter writer, LyraReleaseNote entry)
    {
        writer.WriteStartObject();
        writer.WriteString("version", entry.Version);
        if (entry.Date is { } date)
        {
            writer.WriteString("date", date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        if (!string.IsNullOrWhiteSpace(entry.Title))
        {
            writer.WriteString("title", entry.Title);
        }

        writer.WriteStartArray("changes");
        foreach (var change in entry.Changes)
        {
            writer.WriteStringValue(change);
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }
}
