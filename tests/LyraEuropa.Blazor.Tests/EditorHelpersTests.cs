using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The small parts of the editors read on their own: the format state and selection the surface script
/// sends, the delimited table reader, sanitizer policies merged, extension sets, the toolbar's rules,
/// the defaults of an extension and of a proofreader, the character palette and the secret code block.
/// </summary>
public sealed class EditorHelpersTests : LyraBunitContext
{
    [Theory]
    [InlineData(null)]
    [InlineData("b|h1|left")]
    public void FormatState_ThatIsNotFourParts_IsEmpty(string? state) =>
        Assert.Same(HtmlEditorFormatState.Empty, HtmlEditorFormatState.Parse(state));

    [Fact]
    public void FormatState_EmptyParts_TakeTheDefaults()
    {
        var state = HtmlEditorFormatState.Parse("b i|||");

        Assert.Equal(["b", "i"], state.Marks.Order(StringComparer.Ordinal));
        Assert.Equal(("p", "left", "normal"), (state.Block, state.Align, state.Size));
    }

    [Fact]
    public void Selection_ReadsClassesAndSpansOnlyWhenWellFormed()
    {
        var selection = LyraHtmlEditorSelection.Parse("""
            {"collapsed":false,"ancestors":[
              {"tag":"td","classes":"plain","colspan":"2","rowspan":0},
              {"tag":"td","classes":["a",1],"colspan":3,"rowspan":2},
              {"tag":"td","colspan":1e12}
            ]}
            """);

        Assert.Empty(selection.Ancestors[0].CssClasses);
        Assert.Equal((1, 1), (selection.Ancestors[0].ColumnSpan, selection.Ancestors[0].RowSpan));
        Assert.Equal(["a"], selection.Ancestors[1].CssClasses);
        Assert.Equal((3, 2), (selection.Ancestors[1].ColumnSpan, selection.Ancestors[1].RowSpan));
        Assert.Equal(1, selection.Ancestors[2].ColumnSpan);
    }

    [Fact]
    public void TableFile_ReadsBothLineEnds_AndShapesNothingIntoNothing()
    {
        var rows = HtmlEditorTableFile.ReadDelimited("a,b\r\nc,d\re,f\r", ',', out _);

        Assert.Equal([["a", "b"], ["c", "d"], ["e", "f"]], rows.Select(row => row.ToArray()));
        Assert.Empty(HtmlEditorTableFile.Shape([[" "], []], out _));
        Assert.Equal("<table><tbody></tbody></table>", HtmlEditorTableFile.ToHtml([], header: true));
    }

    [Fact]
    public void SanitizerPolicies_MergedKeepWhatTheSecondAllows()
    {
        var open = new LyraHtmlSanitizerPolicy { AllowAnyClass = true, AllowDataAttributes = true, AllowImageDataUris = true };
        var merged = LyraHtmlSanitizerPolicy.Merge(new LyraHtmlSanitizerPolicy(), open)!;
        var reversed = LyraHtmlSanitizerPolicy.Merge(open, new LyraHtmlSanitizerPolicy())!;

        Assert.True(merged.AllowAnyClass && merged.AllowDataAttributes && merged.AllowImageDataUris);
        Assert.True(reversed.AllowAnyClass && reversed.AllowDataAttributes && reversed.AllowImageDataUris);
    }

    [Fact]
    public void ExtensionSet_OfNoExtension_IsTheEmptySet()
    {
        Assert.Same(HtmlEditorExtensionSet.For(null), HtmlEditorExtensionSet.For([]));
    }

    [Theory]
    [InlineData(LyraHtmlEditorAction.Bold, false, false)]
    [InlineData(LyraHtmlEditorAction.Bold, true, true)]
    [InlineData(LyraHtmlEditorAction.Separator, true, false)]
    [InlineData(LyraHtmlEditorAction.BlockFormat, true, false)]
    [InlineData(LyraHtmlEditorAction.FontSize, true, false)]
    [InlineData(LyraHtmlEditorAction.ChangeCase, true, false)]
    public void Toolbar_PutsInItsMenuOnlyPlacedCommandsThatAreNotLists(LyraHtmlEditorAction action, bool overflow, bool inMenu) =>
        Assert.Equal(inMenu, HtmlEditorToolbar.InMenu(new LyraHtmlEditorCommand("c", action) { Overflow = overflow }));

    [Theory]
    [InlineData(LyraHtmlEditorAction.SetCellSpan, "HtmlEditorSetCellSpan")]
    [InlineData(LyraHtmlEditorAction.Highlight, "HtmlEditorHighlight")]
    [InlineData(LyraHtmlEditorAction.Custom, "HtmlEditorCustomCommand")]
    [InlineData(LyraHtmlEditorAction.Bold, "HtmlEditorBold")]
    [InlineData(LyraHtmlEditorAction.ToggleSource, "HtmlEditorSource")]
    [InlineData(LyraHtmlEditorAction.Paste, "HtmlEditorPaste")]
    [InlineData(LyraHtmlEditorAction.Separator, "HtmlEditorCustomCommand")]
    [InlineData((LyraHtmlEditorAction)9999, "HtmlEditorCustomCommand")]
    public void Toolbar_NamesEveryAction(LyraHtmlEditorAction action, string key) =>
        Assert.Equal(key, HtmlEditorToolbar.LabelKey(action));

    [Fact]
    public void Toolbar_GivesEachBuiltInActionItsIcon_AndKeepsACommandsOwnIcon()
    {
        Assert.Equal(LyraIconName.TextB, HtmlEditorToolbar.IconOf(new LyraHtmlEditorCommand("b", LyraHtmlEditorAction.Bold)));
        Assert.Equal(LyraIconName.FileHtml, HtmlEditorToolbar.IconOf(new LyraHtmlEditorCommand("s", LyraHtmlEditorAction.ToggleSource)));
        Assert.Equal(LyraIconName.Copy, HtmlEditorToolbar.IconOf(new LyraHtmlEditorCommand("c", LyraHtmlEditorAction.Copy)));
        Assert.Null(HtmlEditorToolbar.IconOf(new LyraHtmlEditorCommand("x", LyraHtmlEditorAction.Cut)));
        Assert.Null(HtmlEditorToolbar.IconOf(new LyraHtmlEditorCommand("u", LyraHtmlEditorAction.Custom)));
        Assert.Null(HtmlEditorToolbar.IconOf(new LyraHtmlEditorCommand("z", (LyraHtmlEditorAction)9999)));
        Assert.Equal(LyraIconName.Smiley,
            HtmlEditorToolbar.IconOf(new LyraHtmlEditorCommand("o", LyraHtmlEditorAction.Bold) { Icon = LyraIconName.Smiley }));
    }

    [Fact]
    public void Toolbar_DrawsTheHighlighter_AndATableActionWaitsForATable()
    {
        Assert.Equal(LyraIconName.Highlighter, HtmlEditorToolbar.IconOf(new LyraHtmlEditorCommand("h", LyraHtmlEditorAction.Highlight)));
        var addRow = new LyraHtmlEditorCommand("r", LyraHtmlEditorAction.AddRowAbove);
        var inTable = HtmlEditorFormatState.Parse("intable|p|left|normal");

        Assert.True(HtmlEditorToolbar.IsDisabled(addRow, false, LyraHtmlEditorMode.Visual, null, HtmlEditorFormatState.Empty, true, true));
        Assert.False(HtmlEditorToolbar.IsDisabled(addRow, false, LyraHtmlEditorMode.Visual, null, inTable, true, true));
        Assert.True(HtmlEditorToolbar.IsDisabled(addRow, false, LyraHtmlEditorMode.Source, null, inTable, true, true));
        // A command's own rule reads no caret in the source face.
        LyraHtmlEditorSelection? read = LyraHtmlEditorSelection.Parse(null);
        var stamp = new LyraHtmlEditorCommand("s", LyraHtmlEditorAction.Custom) { Enabled = caret => (read = caret) is null };
        Assert.False(HtmlEditorToolbar.IsDisabled(stamp, false, LyraHtmlEditorMode.Source, LyraHtmlEditorSelection.Parse(null), inTable, true, true));
        Assert.Null(read);
    }

    private sealed class PlainExtension : LyraHtmlEditorExtension;

    private sealed class PlainProofreader : LyraHtmlEditorProofreader
    {
        public override Task<IReadOnlyList<LyraHtmlEditorProofreadingIssue>> CheckAsync(
            IReadOnlyList<LyraHtmlEditorProofreadingText> texts, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<LyraHtmlEditorProofreadingIssue>>([]);
    }

    [Fact]
    public async Task ExtensionAndProofreaderDefaults_DoNothingAndOfferNothing()
    {
        var extension = new PlainExtension();
        var proofreader = new PlainProofreader();

        await extension.OnSelectionChangedAsync(LyraHtmlEditorSelection.Parse(null));
        Assert.Null(await extension.SuggestAsync("Bonj"));
        Assert.Empty(await proofreader.SuggestAsync(null!, null!, Xunit.TestContext.Current.CancellationToken));
        Assert.False(proofreader.CanIgnoreAll);
        Assert.False(proofreader.CanAddToDictionary);
        await proofreader.IgnoreAllAsync("teh", "en");
        await proofreader.AddToDictionaryAsync("teh", "en");
    }

    [Fact]
    public void CharacterPalette_OffersTheCaseToggleOnlyForLettersThatHaveOne()
    {
        var symbols = Render<LyraCharacterPalette>(parameters => parameters.Add(component => component.Characters, ["", "€", "→"]));
        var letters = Render<LyraCharacterPalette>(parameters => parameters.Add(component => component.Characters, ["", "é"]));

        Assert.Empty(symbols.FindAll(".lyra-character-palette__case"));
        Assert.Single(letters.FindAll(".lyra-character-palette__case"));
        Assert.Equal(2, symbols.FindAll(".lyra-character-palette__character").Count);
    }

    [Theory]
    [InlineData("", 4, "")]
    [InlineData("abcdefghij", 0, "••••••••")]
    [InlineData("abcdefghij", 4, "••••••••")]
    [InlineData("abcdefghijkl", 4, "abcd••••••••ijkl")]
    public void CodeBlock_Mask_KeepsBothEndsOnlyWhenTheyStayApart(string value, int visible, string expected) =>
        Assert.Equal(expected, LyraCodeBlock.Mask(value, visible));

    [Fact]
    public void SecretCodeBlock_RevealsAndHidesItsValue_WithoutACopyButton()
    {
        var block = Render<LyraCodeBlock>(parameters => parameters
            .Add(component => component.Code, "sk-abcdefghijkl")
            .Add(component => component.Secret, true)
            .Add(component => component.ShowCopy, false));
        Assert.Empty(block.FindAll(".lyra-code-block__copy"));
        Assert.Contains("lyra-code-block__masked", block.Find("code").ClassList);

        block.Find(".lyra-code-block__reveal").Click();
        Assert.True(block.Instance.IsRevealed);
        Assert.Equal("sk-abcdefghijkl", block.Find("code").TextContent);
        Assert.Equal("true", block.Find(".lyra-code-block__reveal").GetAttribute("aria-pressed"));

        block.Find(".lyra-code-block__reveal").Click();
        Assert.False(block.Instance.IsRevealed);
    }

    [Fact]
    public async Task CodeBlock_CopiedTwice_KeepsOneClipboard()
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);
        module.Setup<bool>("copyText", _ => true).SetResult(true);
        var block = Render<LyraCodeBlock>(parameters => parameters.Add(component => component.Code, "dotnet test"));

        Assert.True(await block.InvokeAsync(block.Instance.CopyAsync));
        Assert.True(await block.InvokeAsync(block.Instance.CopyAsync));

        Assert.Equal(2, module.Invocations["copyText"].Count);
    }

    [Fact]
    public void CodeBlock_RefusesANegativeVisibleCount() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Render<LyraCodeBlock>(parameters => parameters
            .Add(component => component.Code, "x")
            .Add(component => component.VisibleCharacters, -1)));
}
