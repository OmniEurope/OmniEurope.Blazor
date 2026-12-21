using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="LyraAnsiText"/> and the <see cref="LyraLogViewer.AnsiMode"/> of the log viewer: what is
/// drawn for a line with escape sequences in each <see cref="LyraAnsiMode"/>, and that a search, its marks
/// and the line numbers run on the displayed text while the line stays as written.
/// </summary>
public sealed class AnsiRenderTests : LyraBunitContext
{
    private const string Esc = "\u001b";

    /// <summary>The line a client application showed with its escape characters invisible and its brackets visible.</summary>
    private const string ClientLine = Esc + "[90m3:27PM" + Esc + "[0m " + Esc + "[32mINF" + Esc + "[0m " + Esc + "[1mno leaks found" + Esc + "[0m";

    private const string Plain = "3:27PM INF no leaks found";

    private BunitJSModuleInterop Module() => JSInterop.SetupModule(LyraModules.LogViewer);

    private IRenderedComponent<LyraLogViewer> RenderViewer(LyraAnsiMode? mode, string? search = null, string text = ClientLine, LyraLogLevel level = LyraLogLevel.Information)
    {
        Module();
        return Render<LyraLogViewer>(parameters =>
        {
            parameters.Add(viewer => viewer.Lines, [new LyraLogLine(text, level)]).Add(viewer => viewer.TimeZone, TimeZoneInfo.Utc);
            if (mode is { } value)
            {
                parameters.Add(viewer => viewer.AnsiMode, value);
            }

            if (search is not null)
            {
                parameters.Add(viewer => viewer.ShowSearch, true).Add(viewer => viewer.SearchText, search);
            }
        });
    }

    // ---- LyraAnsiText -------------------------------------------------------------------------------

    [Fact]
    public void AnsiText_Renders_ByDefault_ColoursAndBold_WithoutAnyBracketOrEscape()
    {
        var cut = Render<LyraAnsiText>(parameters => parameters.Add(text => text.Text, ClientLine));

        Assert.Equal(Plain, cut.Find(".lyra-ansi").TextContent);
        Assert.Equal("INF", cut.Find(".lyra-ansi-fg-2").TextContent);
        Assert.Equal("3:27PM", cut.Find(".lyra-ansi-fg-8").TextContent);
        Assert.Equal("no leaks found", cut.Find(".lyra-ansi-bold").TextContent);
        Assert.DoesNotContain("[", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain(Esc, cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void AnsiText_Hide_ShowsPlainText_AndDrawsNothing()
    {
        var cut = Render<LyraAnsiText>(parameters => parameters.Add(text => text.Text, ClientLine).Add(text => text.Mode, LyraAnsiMode.Hide));

        Assert.Equal(Plain, cut.Find(".lyra-ansi").TextContent);
        Assert.Empty(cut.FindAll(".lyra-ansi span"));
        Assert.DoesNotContain("[", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain(Esc, cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void AnsiText_Raw_ShowsTheLineAsWritten_CodesVisible()
    {
        var cut = Render<LyraAnsiText>(parameters => parameters.Add(text => text.Text, ClientLine).Add(text => text.Mode, LyraAnsiMode.Raw));

        Assert.Equal(ClientLine, cut.Find(".lyra-ansi").TextContent);
        Assert.Contains("[90m", cut.Find(".lyra-ansi").TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll(".lyra-ansi span"));
    }

    [Fact]
    public void AnsiText_DrawsEveryAttribute_AndAMarkupCharacterOfTheTextIsEncoded()
    {
        var cut = Render<LyraAnsiText>(parameters => parameters.Add(
            text => text.Text,
            Esc + "[2;3;4;31;44m<b>&" + Esc + "[0m"));

        var run = cut.Find(".lyra-ansi > span");
        Assert.Equal("<b>&", run.TextContent);
        Assert.Equal(["lyra-ansi-dim", "lyra-ansi-italic", "lyra-ansi-underline", "lyra-ansi-fg-1", "lyra-ansi-bg-4"], run.ClassList);
        Assert.Empty(cut.FindAll(".lyra-ansi b"));
    }

    [Fact]
    public void AnsiText_WithoutText_IsAnEmptySpan_AndKeepsTheComponentAttributes()
    {
        var cut = Render<LyraAnsiText>(parameters => parameters
            .Add(text => text.Id, "cell")
            .Add(text => text.Class, "mine")
            .AddUnmatched("data-row", "7"));

        var span = cut.Find("span.lyra-ansi");
        Assert.Equal(string.Empty, span.TextContent);
        Assert.Equal("cell", span.Id);
        Assert.Contains("mine", span.ClassList);
        Assert.Equal("7", span.GetAttribute("data-row"));
    }

    [Fact]
    public void AnsiText_ChangesWithItsMode()
    {
        var cut = Render<LyraAnsiText>(parameters => parameters.Add(text => text.Text, ClientLine));
        Assert.Equal(Plain, cut.Find(".lyra-ansi").TextContent);

        cut.Render(parameters => parameters.Add(text => text.Text, ClientLine).Add(text => text.Mode, LyraAnsiMode.Raw));

        Assert.Equal(ClientLine, cut.Find(".lyra-ansi").TextContent);
    }

    // ---- LyraLogViewer ------------------------------------------------------------------------------

    [Fact]
    public void LogViewer_DefaultsToRender()
    {
        Assert.Equal(LyraAnsiMode.Render, new LyraLogViewer().AnsiMode);

        var viewer = RenderViewer(null);

        Assert.Equal(Plain, viewer.Find(".lyra-log-viewer__text").TextContent);
        Assert.Equal("INF", viewer.Find(".lyra-log-viewer__text .lyra-ansi-fg-2").TextContent);
        Assert.Equal("no leaks found", viewer.Find(".lyra-log-viewer__text .lyra-ansi-bold").TextContent);
    }

    [Theory]
    [InlineData(LyraAnsiMode.Render)]
    [InlineData(LyraAnsiMode.Hide)]
    public void LogViewer_RenderAndHide_ShowNeitherABracketNorTheEscape(LyraAnsiMode mode)
    {
        var viewer = RenderViewer(mode);

        var text = viewer.Find(".lyra-log-viewer__text").TextContent;
        Assert.Equal(Plain, text);
        Assert.DoesNotContain("[", viewer.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain(Esc, viewer.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void LogViewer_Hide_DrawsNothing()
    {
        var viewer = RenderViewer(LyraAnsiMode.Hide);

        Assert.Empty(viewer.FindAll(".lyra-log-viewer__text span"));
    }

    [Fact]
    public void LogViewer_Raw_ShowsTheCodes()
    {
        var viewer = RenderViewer(LyraAnsiMode.Raw);

        var text = viewer.Find(".lyra-log-viewer__text").TextContent;
        Assert.Equal(ClientLine, text);
        Assert.Contains("[32mINF", text, StringComparison.Ordinal);
        Assert.Empty(viewer.FindAll(".lyra-log-viewer__text span"));
    }

    [Fact]
    public void LogViewer_TheLineStaysAsWritten_WhateverTheMode()
    {
        var lines = new[] { new LyraLogLine(ClientLine) };
        Module();
        foreach (var mode in Enum.GetValues<LyraAnsiMode>())
        {
            Render<LyraLogViewer>(parameters => parameters
                .Add(viewer => viewer.Lines, lines)
                .Add(viewer => viewer.AnsiMode, mode)
                .Add(viewer => viewer.TimeZone, TimeZoneInfo.Utc));
        }

        Assert.Equal(ClientLine, lines[0].Text);
    }

    [Fact]
    public void LogViewer_ASearchRunsOnTheTextWithoutCodes_AndMarksAcrossRuns()
    {
        var viewer = RenderViewer(LyraAnsiMode.Render, "inf no");

        Assert.Equal("0 sur 1", viewer.Find(".lyra-log-viewer__matches").TextContent);
        Assert.False(viewer.Find(".lyra-log-viewer__previous").HasAttribute("disabled"));
        Assert.Equal("INF no", string.Concat(viewer.FindAll("mark.lyra-log-viewer__match").Select(mark => mark.TextContent)));
        Assert.Equal(Plain, viewer.Find(".lyra-log-viewer__text").TextContent);
        Assert.Equal("INF", viewer.Find(".lyra-log-viewer__text .lyra-ansi-fg-2 mark").TextContent);
    }

    [Theory]
    [InlineData(LyraAnsiMode.Render)]
    [InlineData(LyraAnsiMode.Hide)]
    public void LogViewer_ACodeIsNotFound_WhenItIsNotDisplayed(LyraAnsiMode mode)
    {
        var viewer = RenderViewer(mode, "[32m");

        Assert.Equal("Aucune correspondance", viewer.Find(".lyra-log-viewer__matches").TextContent);
        Assert.Empty(viewer.FindAll("mark"));
    }

    [Fact]
    public void LogViewer_ACodeIsFound_InRaw()
    {
        var viewer = RenderViewer(LyraAnsiMode.Raw, "[32m");

        Assert.Equal("[32m", Assert.Single(viewer.FindAll("mark.lyra-log-viewer__match")).TextContent);
        Assert.False(viewer.Find(".lyra-log-viewer__previous").HasAttribute("disabled"));
    }

    [Fact]
    public void LogViewer_ChangingTheModeSearchesAgain()
    {
        var viewer = RenderViewer(LyraAnsiMode.Render, "[32m");
        Assert.True(viewer.Find(".lyra-log-viewer__previous").HasAttribute("disabled"));

        viewer.Render(parameters => parameters
            .Add(component => component.Lines, [new LyraLogLine(ClientLine)])
            .Add(component => component.TimeZone, TimeZoneInfo.Utc)
            .Add(component => component.ShowSearch, true)
            .Add(component => component.SearchText, "[32m")
            .Add(component => component.AnsiMode, LyraAnsiMode.Raw));

        Assert.False(viewer.Find(".lyra-log-viewer__previous").HasAttribute("disabled"));
        Assert.Single(viewer.FindAll("mark.lyra-log-viewer__match"));
    }

    [Fact]
    public void LogViewer_LineNumbersAndLevelsAreUntouched()
    {
        Module();
        var viewer = Render<LyraLogViewer>(parameters => parameters
            .Add(component => component.Lines,
            [
                new LyraLogLine(ClientLine),
                new LyraLogLine(Esc + "[31mdisk " + Esc + "[1mfull" + Esc + "[0m", LyraLogLevel.Warning),
            ])
            .Add(component => component.TimeZone, TimeZoneInfo.Utc));

        Assert.Equal(["1", "2"], viewer.FindAll(".lyra-log-viewer__number").Select(number => number.TextContent));
        Assert.Equal(["3:27PM INF no leaks found", "disk full"], viewer.FindAll(".lyra-log-viewer__text").Select(text => text.TextContent));
        Assert.Single(viewer.FindAll(".lyra-log-viewer__line--warning"));
    }

    // ---- The markup helper --------------------------------------------------------------------------

    [Fact]
    public void Pieces_CutTheMatchesAtTheRunsBoundaries()
    {
        var pieces = LyraAnsiMarkup.Pieces(Esc + "[31mab" + Esc + "[32mcd" + Esc + "[0mef", LyraAnsiMode.Render, "bcd");

        Assert.Equal(
            [("a", false), ("b", true), ("cd", true), ("ef", false)],
            pieces.Select(piece => (piece.Text, piece.Matched)));
        Assert.Equal([1, 1, 2, null], pieces.Select(piece => piece.Style?.Foreground));
    }

    [Fact]
    public void Pieces_OfAPlainLineWithoutSearch_AreOneUnstyledRun()
    {
        var piece = Assert.Single(LyraAnsiMarkup.Pieces("plain", LyraAnsiMode.Render, null));

        Assert.Equal("plain", piece.Text);
        Assert.Null(LyraAnsiMarkup.ClassOf(piece.Style!));
    }

    [Fact]
    public void DisplayText_OfNullInRawMode_IsEmpty_AndOtherwiseTheLineAsWritten()
    {
        Assert.Equal(string.Empty, LyraAnsiMarkup.DisplayText(null, LyraAnsiMode.Raw));
        Assert.Equal(ClientLine, LyraAnsiMarkup.DisplayText(ClientLine, LyraAnsiMode.Raw));
        Assert.Equal(Plain, LyraAnsiMarkup.DisplayText(ClientLine, LyraAnsiMode.Hide));
    }

    [Fact]
    public void ClassOf_IgnoresAColourOutsideTheSixteen_ButKeepsTheOtherAttributes()
    {
        Assert.Null(LyraAnsiMarkup.ClassOf(new LyraAnsiSegment("x", Foreground: 16, Background: -1)));
        Assert.Null(LyraAnsiMarkup.ClassOf(new LyraAnsiSegment("x", Foreground: -1, Background: 16)));
        Assert.Equal("lyra-ansi-bold lyra-ansi-fg-15 lyra-ansi-bg-0", LyraAnsiMarkup.ClassOf(new LyraAnsiSegment("x", Bold: true, Foreground: 15, Background: 0)));
    }
}
