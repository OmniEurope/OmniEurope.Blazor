using System.Xml.Linq;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The release notes of the showcase (site/LyraEuropa.Blazor.Showcase/wwwroot/release-notes.json): the published file is in the
/// format, its newest entry is the version of the library the showcase presents, and a click on that version, in the
/// application menu, lists every entry. That the published showcase registers and serves them is proved in a browser
/// (eng/scripts-probe/app-menu-version.mjs).
/// </summary>
public sealed class ShowcaseReleaseNotesTests : LyraBunitContext
{
    private static readonly string Published = File.ReadAllText(Path.Combine(
        RepositoryRootLocator.Find(), "site", "LyraEuropa.Blazor.Showcase", "wwwroot", "release-notes.json"));

    [Fact]
    public void TheNewestEntry_IsTheVersionOfTheLibrary()
    {
        var entries = LyraReleaseInfo.Parse(Published).Entries;

        Assert.Equal(typeof(LyraButton).Assembly.GetName().Version?.ToString(3), entries[0].Version);
        Assert.Equal(entries.Count, entries.Select(entry => entry.Version).Distinct(StringComparer.Ordinal).Count());
        var dates = entries.Where(entry => entry.Date is not null).Select(entry => entry.Date!.Value).ToArray();
        Assert.Equal(dates.OrderDescending(), dates);
    }

    /// <summary>A delivery pipeline builds the solution with <c>-p:Version</c> set to the number of its own release: the library keeps the one of its project.</summary>
    [Fact]
    public void TheVersionOfTheLibrary_IsTheOneOfItsProject_WhateverTheBuildPasses()
    {
        var project = XDocument.Load(Path.Combine(RepositoryRootLocator.Find(), "src", "LyraEuropa.Blazor", "LyraEuropa.Blazor.csproj")).Root!;

        Assert.Equal("Version", project.Attribute("TreatAsLocalProperty")?.Value);
        Assert.Equal(Assert.Single(project.Descendants("Version")).Value, typeof(LyraButton).Assembly.GetName().Version?.ToString(3));
    }

    [Fact]
    public void AClickOnTheVersion_ListsEveryEntry()
    {
        ShowcaseLanguageTests.WithUiCulture("en-IE", () =>
        {
            Services.AddShowcaseShell(":root { --lyra-color-accent: #2563eb; }");
            Services.AddLyraEuropaReleaseNotes();
            JSInterop.SetupModule(LyraModules.NewVersion).Setup<string?>("readText", "release-notes.json").SetResult(Published);
            var layout = this.RenderShowcaseLayout();

            layout.Find("button.lyra-app-menu__trigger").Click();
            layout.Find("button.lyra-app-menu__release-notes").Click();

            layout.WaitForAssertion(() => Assert.Equal(
                LyraReleaseInfo.Parse(Published).Entries.Select(entry => $"{entry.Version} : {entry.Title}"),
                layout.FindAll(".lyra-release-notes-dialog .lyra-timeline__title").Select(title => title.TextContent.Trim())));
        });
    }
}
