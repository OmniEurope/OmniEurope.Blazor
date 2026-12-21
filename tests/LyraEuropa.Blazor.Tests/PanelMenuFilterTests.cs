using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Resources;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The panel menu filter: typing narrows the entries, the groups above a match unfold without the
/// host's Expanded being touched, and clearing the text gives back exactly what was there before. Every
/// test reads the DOM, since "shown" is a matter of the hidden attribute (an element with it is out of
/// the tab order and of the accessibility tree) on the entry or on a group above it.
/// </summary>
public sealed class PanelMenuFilterTests : LyraBunitContext
{
    private const string Open = "lyra-panel-menu__group--open";
    private const string Closed = "lyra-panel-menu__group--closed";
    private const string ReportsToggle = "#g-reports > .lyra-panel-menu__summary > .lyra-panel-menu__toggle";

    private static string[] AllIds => ["g-reports", "g-monthly", "l-january", "l-february", "l-summary", "g-settings", "l-general", "l-security", "l-cafe"];

    [Fact]
    public void AMatchingEntryIsShownWithTheGroupsAboveItAndTheOthersAreHidden()
    {
        var host = Render<PanelMenuFilterTestHost>();

        host.Find("input[type=search]").Input("janv");

        Assert.Equal(["g-reports", "g-monthly", "l-january"], Shown(host));
        Assert.True(host.Find("#l-february").HasAttribute("hidden"));
        Assert.True(host.Find("#l-cafe").HasAttribute("hidden"));
    }

    [Fact]
    public void TheGroupsAboveAMatchAreUnfoldedWithoutTheHostBeingTold()
    {
        var host = Render<PanelMenuFilterTestHost>();
        Assert.Contains(Closed, host.Find("#g-reports").ClassName);

        host.Find("input[type=search]").Input("janv");

        Assert.Contains(Open, host.Find("#g-reports").ClassName);
        Assert.Contains(Open, host.Find("#g-monthly").ClassName);
        Assert.False(host.Find("#g-reports > .lyra-panel-menu__children").HasAttribute("hidden"));
        Assert.Equal("true", host.Find(ReportsToggle).GetAttribute("aria-expanded"));
        Assert.Empty(host.Instance.ExpandedReports);
        Assert.False(host.Instance.ReportsExpanded);
    }

    [Fact]
    public void ClearingTheTextGivesBackTheStateTheGroupsHadBeforeAndShowsEveryEntry()
    {
        var host = Render<PanelMenuFilterTestHost>();
        host.Find("input[type=search]").Input("janv");

        host.Find("input[type=search]").Input(string.Empty);

        Assert.Equal(AllIds, Shown(host, includeClosedGroups: true));
        Assert.Contains(Closed, host.Find("#g-reports").ClassName);
        Assert.Contains(Closed, host.Find("#g-monthly").ClassName);
        Assert.True(host.Find("#g-reports > .lyra-panel-menu__children").HasAttribute("hidden"));
        Assert.Empty(host.Instance.ExpandedReports);
        Assert.DoesNotContain(host.FindAll("[hidden]"), element => !element.ClassList.Contains("lyra-panel-menu__children"));
    }

    [Fact]
    public void AGroupTheReaderOpenedByHandIsStillOpenAfterTheFilterWasAppliedAndCleared()
    {
        var host = Render<PanelMenuFilterTestHost>();
        host.Find(ReportsToggle).Click();
        Assert.Equal([true], host.Instance.ExpandedReports);

        host.Find("input[type=search]").Input("param");
        Assert.Contains(Closed, host.Find("#g-monthly").ClassName);
        host.Find("input[type=search]").Input(string.Empty);

        Assert.Contains(Open, host.Find("#g-reports").ClassName);
        Assert.Equal([true], host.Instance.ExpandedReports);
    }

    [Fact]
    public void FoldingAGroupWhileFilteredStaysWithTheFilterAndTheHostKeepsItsOwnState()
    {
        var host = Render<PanelMenuFilterTestHost>();
        host.Find("input[type=search]").Input("janv");
        Assert.Contains(Open, host.Find("#g-reports").ClassName);

        host.Find(ReportsToggle).Click();

        Assert.Contains(Closed, host.Find("#g-reports").ClassName);
        Assert.Empty(host.Instance.ExpandedReports);

        host.Find("input[type=search]").Input(string.Empty);

        Assert.Contains(Closed, host.Find("#g-reports").ClassName);
        Assert.Empty(host.Instance.ExpandedReports);
    }

    [Fact]
    public void ChangingTheTextAgainDropsWhatTheReaderFoldedUnderThePreviousOne()
    {
        var host = Render<PanelMenuFilterTestHost>();
        host.Find("input[type=search]").Input("janv");
        host.Find(ReportsToggle).Click();
        Assert.Contains(Closed, host.Find("#g-reports").ClassName);

        host.Find("input[type=search]").Input("janvi");

        Assert.Contains(Open, host.Find("#g-reports").ClassName);
    }

    [Fact]
    public void AGroupWhoseOwnTextMatchesShowsAllItsEntriesAndNothingElseShows()
    {
        var host = Render<PanelMenuFilterTestHost>();

        host.Find("input[type=search]").Input("param");

        Assert.Equal(["g-settings", "l-general", "l-security"], Shown(host));
        Assert.Contains(Open, host.Find("#g-settings").ClassName);
    }

    [Fact]
    public void ACaseAndAccentInsensitiveTextFindsTheAccentedEntries()
    {
        var host = Render<PanelMenuFilterTestHost>();

        host.Find("input[type=search]").Input("CAFE");
        Assert.Equal(["l-cafe"], Shown(host));

        host.Find("input[type=search]").Input("synthese");
        Assert.Equal(["g-reports", "l-summary"], Shown(host));

        host.Find("input[type=search]").Input("GENERAL");
        Assert.Equal(["g-settings", "l-general"], Shown(host));
    }

    [Fact]
    public void WhenNothingMatchesTheMenuSaysSoInALiveRegionAndShowsNoEntry()
    {
        var host = Render<PanelMenuFilterTestHost>();
        var status = host.Find("p.lyra-panel-menu__empty");
        Assert.Equal("status", status.GetAttribute("role"));
        Assert.Equal(string.Empty, status.TextContent);

        host.Find("input[type=search]").Input("zzz");

        Assert.Empty(Shown(host));
        Assert.Equal(Localized("PanelMenuNoMatch"), host.Find("p.lyra-panel-menu__empty").TextContent);

        host.Find("input[type=search]").Input("cafe");

        Assert.Equal(string.Empty, host.Find("p.lyra-panel-menu__empty").TextContent);
    }

    [Fact]
    public void ATextGivenAtTheFirstRenderFiltersAtOnce()
    {
        var host = Render<PanelMenuFilterTestHost>(parameters => parameters.Add(p => p.Filter, "janv"));

        host.WaitForAssertion(() => Assert.Equal(["g-reports", "g-monthly", "l-january"], Shown(host)));
        Assert.Equal(string.Empty, host.Find("p.lyra-panel-menu__empty").TextContent);
    }

    [Fact]
    public void TheHostCanDriveTheFilterFromItsOwnFieldWithoutTheBuiltInOne()
    {
        var host = Render<PanelMenuFilterTestHost>(parameters => parameters
            .Add(p => p.ShowFilter, false)
            .Add(p => p.Filter, "cafe"));

        Assert.Empty(host.FindAll("input"));
        Assert.Equal(["l-cafe"], Shown(host));

        host.Render(parameters => parameters.Add(p => p.Filter, null));

        Assert.Equal(AllIds, Shown(host, includeClosedGroups: true));
    }

    [Fact]
    public void TheFieldIsASearchBoxWithAnAccessibleNameAndTheTypedTextIsReportedToTheHost()
    {
        var host = Render<PanelMenuFilterTestHost>();
        var input = host.Find("input");

        Assert.Equal("search", input.GetAttribute("type"));
        Assert.Equal(Localized("PanelMenuFilter"), input.GetAttribute("aria-label"));
        Assert.Equal(Localized("PanelMenuFilter"), input.GetAttribute("placeholder"));

        input.Input("janv");

        Assert.Equal("janv", host.Instance.Filter);
    }

    [Fact]
    public void WithoutShowFilterNoFieldIsRendered()
    {
        var host = Render<PanelMenuFilterTestHost>(parameters => parameters.Add(p => p.ShowFilter, false));

        Assert.Empty(host.FindAll("input"));
        Assert.Empty(host.FindAll("p.lyra-panel-menu__empty"));
    }

    [Fact]
    public void DownToItsIconsTheMenuHasNoFieldAndDoesNotFilter()
    {
        var host = Render<PanelMenuFilterTestHost>(parameters => parameters
            .Add(p => p.Display, LyraPanelMenuDisplay.Icon)
            .Add(p => p.Filter, "zzz"));

        Assert.Empty(host.FindAll("input"));
        Assert.DoesNotContain(host.FindAll("[hidden]"), element => !element.ClassList.Contains("lyra-panel-menu__children"));
        Assert.Empty(host.FindAll("p.lyra-panel-menu__empty"));
    }

    [Fact]
    public void AnEntryAddedWhileFilteredIsJudgedLikeTheOthers()
    {
        var host = Render<PanelMenuFilterTestHost>();
        host.Find("input[type=search]").Input("extra");
        Assert.Equal(Localized("PanelMenuNoMatch"), host.Find("p.lyra-panel-menu__empty").TextContent);

        host.Render(parameters => parameters.Add(p => p.ShowExtra, true));

        host.WaitForAssertion(() =>
        {
            Assert.Equal(string.Empty, host.Find("p.lyra-panel-menu__empty").TextContent);
            Assert.False(host.Find("#g-settings").HasAttribute("hidden"));
            Assert.False(host.Find("#l-extra").HasAttribute("hidden"));
            Assert.Contains(Open, host.Find("#g-settings").ClassName);
            Assert.True(host.Find("#l-general").HasAttribute("hidden"));
        });
        Assert.Empty(host.Instance.ExpandedReports);
    }

    [Fact]
    public void RenamingAnEntryWhileFilteredRefreshesBothAncestorsAndTheNoMatchLine()
    {
        var host = Render<PanelMenuFilterTestHost>(parameters => parameters.Add(component => component.Filter, "audit"));
        Assert.Empty(Shown(host));
        Assert.NotEmpty(host.Find(".lyra-panel-menu__empty").TextContent);

        host.Render(parameters => parameters.Add(component => component.JanuaryText, "Audit mensuel"));
        host.WaitForAssertion(() => Assert.Equal(["g-reports", "g-monthly", "l-january"], Shown(host)));
        Assert.Contains(Open, host.Find("#g-reports").ClassName);
        Assert.Contains(Open, host.Find("#g-monthly").ClassName);
        Assert.Equal(string.Empty, host.Find(".lyra-panel-menu__empty").TextContent);
        Assert.Empty(host.Instance.ExpandedReports);

        host.Render(parameters => parameters.Add(component => component.JanuaryText, "Archives"));
        host.WaitForAssertion(() => Assert.Empty(Shown(host)));
        Assert.NotEmpty(host.Find(".lyra-panel-menu__empty").TextContent);
        Assert.Empty(host.Instance.ExpandedReports);
    }

    [Fact]
    public void RenamingAnUnfilteredEntryDoesNotChangeTheGroupsState()
    {
        var host = Render<PanelMenuFilterTestHost>();
        host.Render(parameters => parameters.Add(component => component.JanuaryText, "Archives"));

        Assert.Contains("Archives", host.Find("#l-january").TextContent, StringComparison.Ordinal);
        Assert.Equal(AllIds, Shown(host, includeClosedGroups: true));
        Assert.Contains(Closed, host.Find("#g-reports").ClassName);
        Assert.Empty(host.Instance.ExpandedReports);
        host.Find("input[type=search]").Input("archives");
        Assert.Equal(["g-reports", "g-monthly", "l-january"], Shown(host));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AGroupInsideAMatchingBranchKeepsItsExplicitState(bool open)
    {
        var host = Render<PanelMenuFilterTestHost>();
        host.Find(ReportsToggle).Click();
        const string monthlyToggle = "#g-monthly > .lyra-panel-menu__summary > .lyra-panel-menu__toggle";
        host.Find(monthlyToggle).Click();
        if (!open) host.Find(monthlyToggle).Click();

        host.Find("input[type=search]").Input("rapports");

        Assert.Equal(open ? "true" : "false", host.Find(monthlyToggle).GetAttribute("aria-expanded"));
        Assert.Equal(!open, host.Find("#g-monthly > .lyra-panel-menu__children").HasAttribute("hidden"));
        Assert.Equal([true], host.Instance.ExpandedReports);
    }

    [Fact]
    public void FilterValuesHandleInactiveQueriesAndMissingEntryText()
    {
        Assert.False(LyraPanelMenuFilter.None.Active);
        Assert.False(LyraPanelMenuFilter.None.Matches("Café"));
        var filter = new LyraPanelMenuFilter("  CAFE  ");
        Assert.Equal("CAFE", filter.Text);
        Assert.True(filter.Matches("Un café"));
        Assert.False(filter.Matches(null));
        Assert.False(filter.Matches("Thé"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AGroupUnderAnInitiallyMatchingAncestorKeepsItsInitialExpansion(bool expanded)
    {
        var host = Render<PanelMenuFilterTestHost>(parameters => parameters
            .Add(component => component.Filter, "rapports")
            .Add(component => component.MonthlyExpanded, expanded));

        Assert.False(host.Find("#g-monthly").HasAttribute("hidden"));
        Assert.Equal(!expanded, host.Find("#g-monthly > .lyra-panel-menu__children").HasAttribute("hidden"));
        Assert.Empty(host.Instance.ExpandedReports);
    }

    [Fact]
    public void MinimalCascadingContextsAndTheirRemovalKeepFilteringSafe()
    {
        // These are valid default-valued internal contexts, not replacements for a real menu.
        // The assertions cover the item's nullable cascading dependency contract through its DOM.
        var context = new LyraPanelMenuContext(LyraPanelMenuDisplay.IconAndText) { Filter = new("absent") };
        var group = new LyraPanelMenuGroupContext(() => { });
        var host = Render<CascadingValue<LyraPanelMenuContext>>(parameters => parameters
            .Add(component => component.Value, context)
            .AddChildContent<CascadingValue<LyraPanelMenuGroupContext>>(parent => parent
                .Add(component => component.Value, group)
                .AddChildContent<LyraPanelMenuItem>(item => item
                    .Add(component => component.Id, "minimal-item")
                    .Add(component => component.Text, "Autre")
                    .Add(component => component.Href, "/other"))));
        var instance = host.FindComponent<LyraPanelMenuItem>().Instance;
        var children = host.Instance.ChildContent!;
        Assert.True(host.Find("#minimal-item").HasAttribute("hidden"));

        host.Render(parameters => parameters
            .Add(component => component.Value, null!)
            .AddChildContent(children));

        Assert.Same(instance, host.FindComponent<LyraPanelMenuItem>().Instance);
        Assert.False(host.Find("#minimal-item").HasAttribute("hidden"));
        Assert.Contains("Autre", host.Find("#minimal-item").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void AFilteredMenuNestedInAStandaloneGroupCanNotifyItsAncestorWithoutAnOuterMenu()
    {
        var host = Render<LyraPanelMenuItem>(parameters => parameters
            .Add(component => component.Text, "Conteneur")
            .Add(component => component.Expanded, true)
            .AddChildContent<LyraPanelMenu>(menu => menu
                .Add(component => component.Filter, "audit")
                .AddChildContent<LyraPanelMenuItem>(item => item
                    .Add(component => component.Id, "nested-match")
                    .Add(component => component.Text, "Audit"))));

        Assert.False(host.Find("#nested-match").HasAttribute("hidden"));
        Assert.Contains("Audit", host.Markup, StringComparison.Ordinal);
    }

    private string Localized(string key) => Services.GetRequiredService<IStringLocalizer<AppStrings>>()[key].Value;

    // The ids of the entries a reader can reach: not hidden themselves and under no hidden element. A
    // group folded by hand hides its children container without the filter being involved, so those
    // are counted as shown only on request.
    private static string[] Shown(IRenderedComponent<PanelMenuFilterTestHost> host, bool includeClosedGroups = false) =>
        [.. AllIds.Where(id =>
        {
            for (IElement? element = host.Find("#" + id); element is not null; element = element.ParentElement)
            {
                if (element.HasAttribute("hidden") && (!includeClosedGroups || !element.ClassList.Contains("lyra-panel-menu__children")))
                {
                    return false;
                }
            }

            return true;
        })];
}
