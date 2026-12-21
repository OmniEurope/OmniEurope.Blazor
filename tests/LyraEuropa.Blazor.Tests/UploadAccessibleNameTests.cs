using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The request of a client application of 2026-11-17 (axe label, label-title-only): the file control of an
/// LyraUpload had no name outside a form field, only descriptions, and an aria-label given to the component
/// landed on its root, a div without a role. The control is now always named.
/// </summary>
public sealed class UploadAccessibleNameTests : LyraBunitContext
{
    [Fact]
    public void AFieldOutsideAFormField_IsNamedByItsBrowseText()
    {
        var upload = Render<LyraUpload>(parameters => parameters
            .Add(component => component.Display, LyraUploadDisplay.Field)
            .Add(component => component.Accept, ".csv,.txt"));

        Assert.Equal("Parcourir", upload.Find("input.lyra-upload__input").GetAttribute("aria-label"));
    }

    [Fact]
    public void AZoneOutsideAFormField_IsNamedByItsPrompt()
    {
        var upload = Render<LyraUpload>();

        var name = upload.Find("input.lyra-upload__input").GetAttribute("aria-label");
        Assert.False(string.IsNullOrWhiteSpace(name));
        Assert.Equal(System.Text.RegularExpressions.Regex.Replace(upload.Find(".lyra-upload__prompt").TextContent.Trim(), @"\s+", " "), name);
    }

    [Fact]
    public void TheLabel_AndElseTheHostAriaLabel_NameTheControl_NeverTheRoot()
    {
        var labelled = Render<LyraUpload>(parameters => parameters
            .Add(component => component.Display, LyraUploadDisplay.Field)
            .Add(component => component.Label, "Fichier de contacts"));
        Assert.Equal("Fichier de contacts", labelled.Find("input.lyra-upload__input").GetAttribute("aria-label"));

        var host = Render<LyraUpload>(parameters => parameters
            .Add(component => component.Display, LyraUploadDisplay.Field)
            .AddUnmatched("aria-label", "Import CSV")
            .AddUnmatched("data-test", "upload"));
        Assert.Equal("Import CSV", host.Find("input.lyra-upload__input").GetAttribute("aria-label"));
        var root = host.Find(".lyra-upload");
        Assert.False(root.HasAttribute("aria-label"));
        Assert.Equal("upload", root.GetAttribute("data-test"));
    }

    [Fact]
    public void HostAttributesWithoutAnAriaLabel_StayOnTheRoot()
    {
        var upload = Render<LyraUpload>(parameters => parameters.AddUnmatched("data-test", "upload"));

        Assert.Equal("upload", upload.Find(".lyra-upload").GetAttribute("data-test"));
        Assert.False(string.IsNullOrWhiteSpace(upload.Find("input.lyra-upload__input").GetAttribute("aria-label")));
    }

    [Fact]
    public void InsideAFormFieldThatLabelsIt_TheLabelForNamesTheControl()
    {
        var field = Render<LyraFormField>(parameters => parameters
            .Add(component => component.For, "contacts")
            .Add(component => component.Label, "Contacts")
            .AddChildContent<LyraUpload>(upload => upload
                .Add(component => component.Id, "contacts")
                .Add(component => component.Display, LyraUploadDisplay.Field)));

        var input = field.Find("input.lyra-upload__input");
        Assert.Equal("contacts", input.Id);
        Assert.False(input.HasAttribute("aria-label"));
        Assert.Equal("contacts", field.Find("label.lyra-label").GetAttribute("for"));
    }

    [Fact]
    public void WithAnId_APageLabelNamesTheControl_NoPromptOverridesIt()
    {
        var upload = Render<LyraUpload>(parameters => parameters.Add(component => component.Id, "supporting"));

        var input = upload.Find("input.lyra-upload__input");
        Assert.Equal("supporting", input.Id);
        Assert.False(input.HasAttribute("aria-label"));
    }
}
