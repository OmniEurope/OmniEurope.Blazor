using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>How <see cref="LyraCodeBlock"/> reads the ANSI sequences of a command output, on screen and in the copy.</summary>
public sealed class CodeBlockAnsiTests : LyraBunitContext
{
    private const string Output = "\u001b[32m●\u001b[0m nginx.service \u001b[1mactive\u001b[0m";
    private const string Plain = "● nginx.service active";

    [Fact]
    public void Render_IsTheDefault_DrawsTheColours_AndShowsNoEscapeCharacter()
    {
        var block = Render<LyraCodeBlock>(parameters => parameters.Add(component => component.Code, Output));

        Assert.Equal(LyraAnsiMode.Render, block.Instance.AnsiMode);
        Assert.Equal("●", block.Find("pre code .lyra-ansi-fg-2").TextContent);
        Assert.Equal("active", block.Find("pre code .lyra-ansi-bold").TextContent);
        Assert.Equal(Plain, block.Find("pre code").TextContent);
        Assert.DoesNotContain('\u001b', block.Find("pre code").TextContent);
        Assert.DoesNotContain("[32m", block.Find("pre code").TextContent);
    }

    [Fact]
    public void Hide_RemovesTheSequences_AndDrawsNothing()
    {
        var block = Render<LyraCodeBlock>(parameters => parameters
            .Add(component => component.Code, Output)
            .Add(component => component.AnsiMode, LyraAnsiMode.Hide));

        Assert.Equal(Plain, block.Find("pre code").TextContent);
        Assert.Empty(block.FindAll("pre code span"));
    }

    [Fact]
    public void Raw_KeepsTheCodeAsWritten()
    {
        var block = Render<LyraCodeBlock>(parameters => parameters
            .Add(component => component.Code, Output)
            .Add(component => component.AnsiMode, LyraAnsiMode.Raw));

        Assert.Equal(Output, block.Find("pre code").TextContent);
        Assert.Empty(block.FindAll("pre code span"));
    }

    [Theory]
    [InlineData(LyraAnsiMode.Render)]
    [InlineData(LyraAnsiMode.Hide)]
    [InlineData(LyraAnsiMode.Raw)]
    public void CodeWithoutSequence_IsUnchanged_InEveryMode(LyraAnsiMode mode)
    {
        var block = Render<LyraCodeBlock>(parameters => parameters
            .Add(component => component.Code, "dotnet test <all>")
            .Add(component => component.AnsiMode, mode));

        Assert.Equal("dotnet test <all>", block.Find("pre code").TextContent);
    }

    [Theory]
    [InlineData(LyraAnsiMode.Render, Plain)]
    [InlineData(LyraAnsiMode.Hide, Plain)]
    [InlineData(LyraAnsiMode.Raw, Output)]
    public void Copy_TakesTheCodeWithoutSequences_ExceptInRaw(LyraAnsiMode mode, string copied)
    {
        var module = JSInterop.SetupSucceedingCopy();
        var block = Render<LyraCodeBlock>(parameters => parameters
            .Add(component => component.Code, Output)
            .Add(component => component.AnsiMode, mode));

        block.Find(".lyra-code-block__copy").Click();

        Assert.Equal(copied, Assert.Single(module.Invocations["copyText"]).Arguments[0]);
    }

    [Fact]
    public void Secret_IsMarkedSensitive_MaskedOrRevealed_OrdinaryCodeIsNot()
    {
        var block = Render<LyraCodeBlock>(parameters => parameters
            .Add(component => component.Code, "sk-1234567890abcdef")
            .Add(component => component.Secret, true));
        Assert.True(block.Find("pre").HasAttribute("data-lyra-sensitive"));

        block.Find(".lyra-code-block__reveal").Click();
        Assert.True(block.Find("pre").HasAttribute("data-lyra-sensitive"));

        block.Render(parameters => parameters.Add(component => component.Secret, false));
        Assert.False(block.Find("pre").HasAttribute("data-lyra-sensitive"));
    }

    [Theory]
    [InlineData(LyraAnsiMode.Render)]
    [InlineData(LyraAnsiMode.Hide)]
    public void Secret_StaysMasked_ShowsNoSequence_AndCopiesTheFullValueWithoutThem(LyraAnsiMode mode)
    {
        var module = JSInterop.SetupSucceedingCopy();
        var block = Render<LyraCodeBlock>(parameters => parameters
            .Add(component => component.Code, "\u001b[31msk-1234567890abcdef\u001b[0m")
            .Add(component => component.Secret, true)
            .Add(component => component.AnsiMode, mode));

        Assert.Equal("sk-1••••••••cdef", block.Find("pre code").TextContent);
        Assert.Contains("lyra-code-block__masked", block.Find("pre code").ClassList);

        block.Find(".lyra-code-block__copy").Click();

        Assert.Equal("sk-1234567890abcdef", Assert.Single(module.Invocations["copyText"]).Arguments[0]);

        block.Find(".lyra-code-block__reveal").Click();

        Assert.Equal("sk-1234567890abcdef", block.Find("pre code").TextContent);
    }

    [Fact]
    public void InlineAndWrap_KeepWorking_WithAnsiContent()
    {
        var block = Render<LyraCodeBlock>(parameters => parameters
            .Add(component => component.Code, Output)
            .Add(component => component.Inline, true)
            .Add(component => component.Wrap, true));

        Assert.Contains("lyra-code-block--inline", block.Find("figure").ClassList);
        Assert.Contains("lyra-code-block--wrap", block.Find("figure").ClassList);
        Assert.Equal("●", block.Find("pre code .lyra-ansi-fg-2").TextContent);
    }
}
