using System.Linq.Expressions;
using LyraEuropa.Blazor.Components;
using Microsoft.Extensions.Logging;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// What an editor asks <see cref="LateInput"/>: whether a text typed just before its removal still belongs to the record
/// its binding reads, however the page wrote that binding, and whether a value the page gives answers what the reader
/// typed. <see cref="EditorLateTextRecordTests"/> plays the same rules through the editors and their pages.
/// </summary>
public sealed class LateInputTests
{
    private const string Loaded = "<p>loaded</p>";

    private readonly RecordingLogger<LateInput> _logger = new();

    private Note _note = new();

    public enum Path
    {
        Cast,
        As,
        ConversionOperator,
        StaticMember,
        ListItem
    }

    /// <summary>A binding that reads the text of <c>_note</c>, and what makes the same binding read another record.</summary>
    private (Expression<Func<string>> Field, Action ShowAnother) Bind(Path path)
    {
        object item = _note;
        var envelope = new Envelope(_note);
        var notes = new List<Note> { _note };
        Shelf.Top = _note;
        return path switch
        {
            Path.Cast => (() => ((Note)item).Text, () => item = new Note()),
            Path.As => (() => (item as Note)!.Text, () => item = new Note()),
            Path.ConversionOperator => (() => ((Note)envelope).Text, () => envelope = new Envelope(new Note())),
            Path.StaticMember => (() => Shelf.Top.Text, () => Shelf.Top = new Note()),
            _ => (() => notes[0].Text, () => notes[0] = new Note())
        };
    }

    [Theory]
    [InlineData(Path.Cast)]
    [InlineData(Path.As)]
    [InlineData(Path.ConversionOperator)]
    [InlineData(Path.StaticMember)]
    [InlineData(Path.ListItem)]
    public void TheRecord_IsFoundThroughEveryWayOfWritingTheBinding(Path path)
    {
        var late = new LateInput();
        var (field, showAnother) = Bind(path);
        late.Follow(field, _note.Text);

        Assert.True(late.Takes(removed: true, "Value", _logger));
        Assert.Empty(_logger.Entries);

        showAnother();

        Assert.False(late.Takes(removed: true, "Value", _logger));
        _logger.AssertSingle(LogLevel.Warning, "is now read from another record");
    }

    [Fact]
    public void ABindingWhoseWayHasLostARecord_DropsTheText()
    {
        var late = new LateInput();
        var cabinet = new Cabinet { Folder = new Folder { Draft = _note } };
        late.Follow((Expression<Func<string>>)(() => cabinet.Folder!.Draft!.Text), _note.Text);

        cabinet.Folder = null;

        Assert.False(late.Takes(removed: true, "Value", _logger));
        _logger.AssertSingle(LogLevel.Warning, "is no longer read from any record");
    }

    [Fact]
    public void ABindingThatFailsByNow_DropsTheText_AndTheWarningCarriesTheFailure()
    {
        var late = new LateInput();
        var notes = new List<Note> { _note };
        late.Follow((Expression<Func<string>>)(() => notes[0].Text), _note.Text);

        notes.Clear();

        Assert.False(late.Takes(removed: true, "Value", _logger));
        _logger.AssertSingle(LogLevel.Warning, "is no longer read from any record");
        Assert.IsType<ArgumentOutOfRangeException>(Assert.Single(_logger.Entries).Exception);
    }

    /// <summary>An editor on screen, showing <paramref name="text"/> read from the record.</summary>
    private LateInput Showing(string text, bool markup = false)
    {
        var late = new LateInput(markup);
        _note = new Note { Text = text };
        late.Follow((Expression<Func<string>>)(() => _note.Text), text);
        return late;
    }

    private static void Type(LateInput late, string text) => late.Give(text, () => { });

    /// <summary>Has the editor show what the page gave, and returns the text the script is told to find on screen.</summary>
    private static async Task<string?> ShowAsync(LateInput late)
    {
        string? answered = null;
        await late.ShowAsync(text =>
        {
            answered = text;
            return Task.CompletedTask;
        });
        return answered;
    }

    /// <summary>
    /// The page's own eight last texts are remembered: one of them typed again and given back is the page putting it back.
    /// An older one is forgotten, so it is taken for the answer to what was typed.
    /// </summary>
    [Theory]
    [InlineData(7, false)]
    [InlineData(8, true)]
    public async Task ATextThePageShowedLongAgo_IsForgottenAfterEightOthers(int others, bool answers)
    {
        var late = Showing("<p>first</p>");
        for (var other = 0; other < others; other++)
        {
            late.Replace($"<p>other {other}</p>");
            await ShowAsync(late);
        }

        Type(late, "<p>first</p>");
        Type(late, "<p>first, and more</p>");

        Assert.Equal(answers, late.Replace("<p>first</p>"));
    }

    [Fact]
    public async Task WhileTheTextOfThePageIsNotShownYet_NothingItGivesIsAnAnswer()
    {
        var late = Showing(Loaded);
        Assert.False(late.Replace("<p>other</p>"));
        // A command of the editor, run before the script showed that text.
        Type(late, "<p>bold</p>");

        Assert.False(late.Replace("<p>bold</p>"));

        Assert.True(late.Replacing);
        Assert.Null(await ShowAsync(late));
        Assert.False(late.Replacing);
    }

    [Fact]
    public async Task WhatTheScriptReportsWhileAnotherTextIsOnItsWay_IsNotWhatItLastSent()
    {
        var late = Showing(Loaded);
        late.Replace("<p>other</p>");
        Type(late, "<p>bold</p>");

        late.Seen("<p>former</p>");
        await ShowAsync(late);

        Assert.True(late.Replace("<p>BOLD</p>"));
        Assert.Equal("<p>bold</p>", await ShowAsync(late));
    }

    [Fact]
    public async Task AnOlderText_CorrectedByTheServer_AnswersIt_SoWhatWasTypedSinceStays()
    {
        var late = Showing(Loaded);
        Type(late, "abc");
        Type(late, "abcd");

        Assert.True(late.Replace("ABC\n"));

        // The script must find the answer itself on screen, which it does not: the letters typed since stay.
        Assert.Equal("ABC\n", await ShowAsync(late));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void ANonBreakingSpaceWrittenAsAnEntity_IsWhiteSpaceInMarkupOnly(bool markup, bool answers)
    {
        var late = Showing(Loaded, markup);
        Type(late, "<p>one&nbsp;two &amp; three</p>");

        Assert.Equal(answers, late.Replace("<p>one two &amp; three</p>"));
    }

    [Fact]
    public void AParagraphHoldingOnlyANonBreakingSpace_IsAnEmptyText_WhichAnswersTheLastOneOnly()
    {
        var late = Showing(Loaded, markup: true);
        Type(late, "<p>&nbsp;</p>");
        Type(late, "<p>x</p>");

        Assert.False(late.Replace("<p>&nbsp;</p>"));
    }

    private sealed class Note
    {
        public string Text { get; set; } = new([.. "<p>note</p>"]);
    }

    private sealed class Cabinet
    {
        public Folder? Folder { get; set; }
    }

    private sealed class Folder
    {
        public Note? Draft { get; set; }
    }

    private sealed class Envelope(Note note)
    {
        public static explicit operator Note(Envelope envelope) => envelope.Content;

        private Note Content { get; } = note;
    }

    private static class Shelf
    {
        public static Note Top { get; set; } = new();
    }
}
