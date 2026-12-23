using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The end content of a form field (client application acceptance review R-8): given one, the control row
/// is marked so the stylesheet lays the control and that content on one line; without one the row is
/// rendered exactly as before.
/// </summary>
public sealed class FormFieldEndContentTests : LyraBunitContext
{
    [Fact]
    public void WithoutEndContent_TheControlRowIsNotMarked()
    {
        var field = Render<LyraFormField>(parameters => parameters
            .Add(component => component.For, "secret")
            .Add(component => component.Label, "Password")
            .AddChildContent("<input id=\"secret\" />"));

        Assert.Equal("lyra-form-field__control", field.Find(".lyra-form-field__control").ClassName);
    }

    [Fact]
    public void WithEndContent_TheControlRowIsMarked_AndHoldsTheControlThenTheEndContent()
    {
        RenderFragment end = builder => builder.AddMarkupContent(0, "<button id=\"generate\">Generate</button>");
        var field = Render<LyraFormField>(parameters => parameters
            .Add(component => component.For, "secret")
            .Add(component => component.Label, "Password")
            .Add(component => component.EndContent, end)
            .AddChildContent("<input id=\"secret\" />"));

        var row = field.Find(".lyra-form-field__control.lyra-form-field__control--end");
        Assert.Equal(["secret", "generate"], row.Children.Select(child => child.Id));
    }
}
