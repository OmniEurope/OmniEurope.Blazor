using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

public sealed class DialogSizeTests : LyraBunitContext
{
    private static readonly string[] SizeModifiers =
        ["lyra-dialog--small", "lyra-dialog--large", "lyra-dialog--xlarge", "lyra-dialog--full"];

    [Fact]
    public void DialogWithoutSize_RendersNoSizeModifier()
    {
        var dialog = RenderDialog(size: null);

        var panel = dialog.Find("section.lyra-dialog");
        Assert.DoesNotContain(panel.ClassList, SizeModifiers.Contains);
        Assert.Null(panel.GetAttribute("style"));
    }

    [Theory]
    [InlineData(LyraDialogSize.Medium, null)]
    [InlineData(LyraDialogSize.Small, "lyra-dialog--small")]
    [InlineData(LyraDialogSize.Large, "lyra-dialog--large")]
    [InlineData(LyraDialogSize.ExtraLarge, "lyra-dialog--xlarge")]
    [InlineData(LyraDialogSize.FullWidth, "lyra-dialog--full")]
    public void EachSize_RendersItsOwnModifierOnly(LyraDialogSize size, string? expected)
    {
        var dialog = RenderDialog(size);

        var panel = dialog.Find("section.lyra-dialog");
        var modifiers = panel.ClassList.Where(SizeModifiers.Contains).ToList();
        if (expected is null)
        {
            Assert.Empty(modifiers);
        }
        else
        {
            Assert.Equal([expected], modifiers);
        }

        Assert.Null(panel.GetAttribute("style"));
    }

    [Fact]
    public void EverySizeValue_HasAStylesheetRuleOrIsTheBaseWidth()
    {
        var css = StylesheetSource.Read();
        foreach (var modifier in SizeModifiers)
        {
            Assert.Contains($".{modifier} {{", css, StringComparison.Ordinal);
        }

        Assert.Equal(5, Enum.GetValues<LyraDialogSize>().Length);
        Assert.Equal(LyraDialogSize.Medium, default(LyraDialogSize));
    }

    [Theory]
    [InlineData(".lyra-dialog", "2rem")]
    [InlineData(".lyra-dialog--full", "1rem")]
    public void EverySize_IsCappedByTheDynamicWindowHeight_AfterAStaticFallback(string selector, string margin)
    {
        // Client application acceptance review R-60: on a phone 100vh counts the room under the address
        // bar, and a centred dialog lost its title and its buttons past both edges.
        var body = ShippedLookTests.Body(selector);
        Assert.Contains($"max-height: calc(100vh - {margin}); max-height: calc(100dvh - {margin})", body, StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyTheContentScrolls_TheHeaderAndTheFooterStayWhole()
    {
        var dialog = ShippedLookTests.Body(".lyra-dialog");
        Assert.Equal("flex", ShippedLookTests.Value(dialog, "display"));
        Assert.Equal("column", ShippedLookTests.Value(dialog, "flex-direction"));
        Assert.Equal("hidden", ShippedLookTests.Value(dialog, "overflow"));

        var content = ShippedLookTests.Body(".lyra-dialog__content");
        Assert.Contains("flex: 1 1 auto", content, StringComparison.Ordinal);
        Assert.Equal("0", ShippedLookTests.Value(content, "min-block-size"));
        Assert.Equal("auto", ShippedLookTests.Value(content, "overflow"));

        var bands = Assert.Single(ShippedLookTests.Rules(), rule => rule.Selector.Contains(".lyra-dialog__header", StringComparison.Ordinal) && rule.Selector.Contains(".lyra-dialog__footer", StringComparison.Ordinal));
        Assert.Equal("none", ShippedLookTests.Value(bands.Body, "flex"));
    }

    [Fact]
    public void RequestSize_ReachesTheDialogRenderedByTheHost()
    {
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        service.OpenDialog(new LyraDialogRequest("Comparer", Content("Deux versions")) { Size = LyraDialogSize.ExtraLarge });

        host.WaitForAssertion(() => Assert.Contains("lyra-dialog--xlarge", host.Find("section.lyra-dialog").ClassList));
    }

    [Fact]
    public void TwoEqualRequests_OpenTwoDialogs_WithoutADuplicateKey()
    {
        // Requests are records: the same dialog opened twice (a button pressed twice) gives two equal
        // values, which must still be two dialogs, not a duplicate render key that breaks the host.
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);
        var content = Content("Deux fois");

        service.OpenDialog(new LyraDialogRequest("Même dialogue", content));
        service.OpenDialog(new LyraDialogRequest("Même dialogue", content));

        host.WaitForAssertion(() => Assert.Equal(2, host.FindAll("section.lyra-dialog").Count));
        service.CloseDialog();
        host.WaitForAssertion(() => Assert.Single(host.FindAll("section.lyra-dialog")));
    }

    [Fact]
    public void RequestWithoutSize_RendersTheHostDialogAtTheBaseWidth()
    {
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        service.OpenDialog(new LyraDialogRequest("Confirmer", Content("Continuer ?")));

        AssertShownAtTheBaseWidth(host, service);
    }

    [Fact]
    public async Task OpenDialogAsyncOfComponentWithSize_PassesTheSizeAndTheParameters_AndAnswersItsResult()
    {
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        var pending = service.OpenDialogAsync<LyraText>(
            "Journal",
            new Dictionary<string, object?>
            {
                [nameof(LyraText.ChildContent)] = (RenderFragment)(content => content.AddContent(0, "Toutes les entrées")),
                [nameof(LyraText.Class)] = "size-probe",
            },
            LyraDialogSize.FullWidth,
            "Fermer le journal");

        host.WaitForAssertion(() => Assert.Equal("Toutes les entrées", host.Find(".size-probe").TextContent));
        Assert.Contains("lyra-dialog--full", host.Find("section.lyra-dialog").ClassList);
        Assert.Equal("Fermer le journal", host.Find(".lyra-dialog__close").GetAttribute("aria-label"));
        Assert.Equal(LyraDialogSize.FullWidth, service.Dialog!.Size);

        service.CloseDialog("lu");

        Assert.Equal("lu", await pending);
    }

    [Fact]
    public void OpenDialogAsyncOfComponentWithoutSize_StaysAtTheBaseWidth()
    {
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        _ = service.OpenDialogAsync<LyraText>("Renommer");

        AssertShownAtTheBaseWidth(host, service);
    }

    private static void AssertShownAtTheBaseWidth(IRenderedComponent<LyraComponentsHost> host, LyraOverlayService service)
    {
        host.WaitForAssertion(() => Assert.NotNull(host.Find("section.lyra-dialog")));
        Assert.DoesNotContain(host.Find("section.lyra-dialog").ClassList, SizeModifiers.Contains);
        Assert.Equal(LyraDialogSize.Medium, service.Dialog!.Size);
    }

    private IRenderedComponent<LyraDialog> RenderDialog(LyraDialogSize? size) => this.RenderFolderDialog(width: null, size);

    private static RenderFragment Content(string value) => DialogTestSetup.Content(value);
}
