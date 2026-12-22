using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The release notes document: what a server answers (version, deployment moment and every entry, never kept by a
/// browser) is what the client reads back; a document out of format is refused with where it fails; and the entries a
/// reader has not seen are those before the version they last ran.
/// </summary>
public sealed class ReleaseInfoTests
{
    private static readonly LyraReleaseNote[] Entries =
    [
        new("2.4.0", new DateOnly(2026, 12, 19), "Exports plus rapides", ["L'export Excel prend deux fois moins de temps.", "Le bouton Exporter reste visible."]),
        new("2.3.0", new DateOnly(2026, 12, 2), null, ["Les dates suivent la langue choisie."]),
        new("2.2.0", null, null, ["Premier historique."])
    ];

    [Fact]
    public void TheDocument_CarriesVersionDateAndChangelog_AndReadsBackAsWritten()
    {
        var deployed = new DateTimeOffset(2026, 12, 19, 10, 42, 0, TimeSpan.Zero);
        var json = new LyraReleaseInfo("2.4.0+abc123", deployed, Entries).ToJson();

        using (var raw = System.Text.Json.JsonDocument.Parse(json))
        {
            Assert.Equal("2.4.0+abc123", raw.RootElement.GetProperty("version").GetString());
            Assert.Equal("2026-12-19T10:42:00Z", raw.RootElement.GetProperty("deployedAt").GetString());
            Assert.Equal(3, raw.RootElement.GetProperty("entries").GetArrayLength());
        }

        var read = LyraReleaseInfo.Parse(json);
        Assert.Equal("2.4.0+abc123", read.Version);
        Assert.Equal(deployed, read.DeployedAt);
        Assert.Equal(3, read.Entries.Count);
        Assert.Equal(Entries[0].Version, read.Entries[0].Version);
        Assert.Equal(Entries[0].Date, read.Entries[0].Date);
        Assert.Equal(Entries[0].Title, read.Entries[0].Title);
        Assert.Equal(Entries[0].Changes, read.Entries[0].Changes);
        Assert.Null(read.Entries[2].Date);
        Assert.Null(read.Entries[1].Title);
    }

    [Fact]
    public void TheDocument_IsServedNeverKept_AsJson()
    {
        Assert.Equal("no-store", LyraReleaseInfo.CacheControl);
        Assert.Equal("application/json; charset=utf-8", LyraReleaseInfo.ContentType);
    }

    [Fact]
    public void AStaticFile_WithEntriesOnly_HasNoVersionNorDate()
    {
        var read = LyraReleaseInfo.Parse("""{ "entries": [ { "version": "1.0.0", "changes": [ " Première version. " ] } ] }""");

        Assert.Null(read.Version);
        Assert.Null(read.DeployedAt);
        Assert.Equal("Première version.", Assert.Single(Assert.Single(read.Entries).Changes));
        Assert.Empty(LyraReleaseInfo.Parse("{}").Entries);
    }

    [Fact]
    public void ABlankTitleOrDate_IsReadAsNone()
    {
        var entry = Assert.Single(LyraReleaseInfo.Parse("""{ "entries": [ { "version": "1.0.0", "title": "  ", "date": "", "changes": [ "a" ] } ] }""").Entries);

        Assert.Null(entry.Title);
        Assert.Null(entry.Date);
    }

    [Theory]
    [InlineData("2.4.0", "2.4.0+abc123", true)]
    [InlineData("2.4.0-RC1", " 2.4.0-rc1 ", true)]
    [InlineData("2.4.0", "2.4.1", false)]
    [InlineData(null, "2.4.0", false)]
    [InlineData("2.4.0", null, false)]
    [InlineData(" ", " ", false)]
    [InlineData(null, null, false)]
    public void TwoVersions_AreTheSameRelease_WhateverTheirBuildAndCase_NeverWhenOneIsMissing(string? left, string? right, bool expected) =>
        Assert.Equal(expected, LyraReleaseInfo.SameVersion(left, right));

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{ "entries": {} }""")]
    [InlineData("""{ "entries": [ 1 ] }""")]
    [InlineData("""{ "entries": [ { "version": "1.0.0", "changes": "a" } ] }""")]
    [InlineData("""{ "entries": [ { "version": "1.0.0", "changes": [ 1 ] } ] }""")]
    [InlineData("""{ "entries": [ { "changes": [ "a" ] } ] }""")]
    [InlineData("""{ "entries": [ { "version": "1.0.0" } ] }""")]
    [InlineData("""{ "entries": [ { "version": "1.0.0", "changes": [] } ] }""")]
    [InlineData("""{ "entries": [ { "version": "1.0.0", "changes": [ " " ] } ] }""")]
    [InlineData("""{ "entries": [ { "version": "1.0.0", "date": "19/12/2026", "changes": [ "a" ] } ] }""")]
    [InlineData("""{ "deployedAt": "hier", "entries": [] }""")]
    [InlineData("""{ "version": 2, "entries": [] }""")]
    public void ADocumentOutOfFormat_IsRefused(string json) =>
        Assert.Throws<FormatException>(() => LyraReleaseInfo.Parse(json));

    [Theory]
    [InlineData("2.3.0", new[] { "2.4.0" })]
    [InlineData("2.3.0+def456", new[] { "2.4.0" })]
    [InlineData("2.2.0", new[] { "2.4.0", "2.3.0" })]
    [InlineData("2.4.0", new string[0])]
    [InlineData("1.0.0", new[] { "2.4.0" })]
    [InlineData(null, new[] { "2.4.0" })]
    public void TheUnseenEntries_AreThoseBeforeTheVersionLastRun(string? seen, string[] expected) =>
        Assert.Equal(expected, new LyraReleaseInfo(null, null, Entries).EntriesSince(seen).Select(entry => entry.Version));
}
