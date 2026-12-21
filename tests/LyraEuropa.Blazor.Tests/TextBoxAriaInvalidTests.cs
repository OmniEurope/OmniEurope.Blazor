using System.Linq.Expressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The <c>aria-invalid</c> a host passes to <see cref="LyraTextBox"/>: kept outside any form, while in a form the
/// messages of the edit context alone decide.
/// </summary>
public sealed class TextBoxAriaInvalidTests : LyraBunitContext
{
    private readonly string _text = string.Empty;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OutsideAForm_TheAttributeOfTheHostIsKept(bool showCopy)
    {
        var box = Render(Box(showCopy));

        Assert.Equal("true", box.Find("input").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void InAForm_OnlyTheMessagesOfTheFormMarkTheField()
    {
        var form = new EditContext(this);
        var messages = new ValidationMessageStore(form);
        var page = Render<EditForm>(parameters => parameters
            .Add(component => component.EditContext, form)
            .Add(component => component.ChildContent, (EditContext _) => Box(showCopy: false)));
        Assert.Null(page.Find("input").GetAttribute("aria-invalid"));

        messages.Add(FieldIdentifier.Create(() => _text), "Refused.");
        page.InvokeAsync(form.NotifyValidationStateChanged);

        Assert.Equal("true", page.Find("input").GetAttribute("aria-invalid"));
    }

    private RenderFragment Box(bool showCopy) => builder =>
    {
        builder.OpenComponent<LyraTextBox>(0);
        builder.AddAttribute(1, "Value", _text);
        builder.AddAttribute(2, "ValueExpression", (Expression<Func<string>>)(() => _text));
        builder.AddAttribute(3, "ShowCopy", showCopy);
        builder.AddAttribute(4, "aria-invalid", "true");
        builder.CloseComponent();
    };
}
