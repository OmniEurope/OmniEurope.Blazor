using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="LyraLink"/> without an address is an action button, and with
/// <see cref="LyraLink.StopPropagation"/> its click and key press never reach a data grid row.
/// </summary>
public sealed class LinkActionAndGridTests : LyraBunitContext
{
    private sealed record Row(int Id, string Name);

    private IRenderedComponent<LyraDataGrid<Row>> RenderGridWithLink(bool stop, List<string> calls, string? href = "doc")
    {
        RenderFragment columns = builder =>
        {
            builder.OpenComponent<LyraDataGridColumn<Row>>(0);
            builder.AddComponentParameter(1, nameof(LyraDataGridColumn<Row>.Key), "act");
            builder.AddComponentParameter(2, nameof(LyraDataGridColumn<Row>.Title), "Action");
            builder.AddComponentParameter(3, nameof(LyraDataGridColumn<Row>.Template), (RenderFragment<Row>)(row => inner =>
            {
                inner.OpenComponent<LyraLink>(0);
                inner.AddComponentParameter(1, nameof(LyraLink.Href), href);
                inner.AddComponentParameter(2, nameof(LyraLink.StopPropagation), stop);
                inner.AddComponentParameter(3, nameof(LyraLink.OnClick), EventCallback.Factory.Create<MouseEventArgs>(this, () => calls.Add("link")));
                inner.AddComponentParameter(4, nameof(LyraLink.ChildContent), (RenderFragment)(c => c.AddContent(0, row.Name)));
                inner.CloseComponent();
            }));
            builder.CloseComponent();
        };

        return Render<LyraDataGrid<Row>>(parameters => parameters
            .Add(g => g.Items, [new Row(1, "Un")])
            .Add(g => g.Columns, columns)
            .Add(g => g.KeyOf, row => row.Id)
            .Add(g => g.OnRowClick, _ => calls.Add("row")));
    }

    [Theory]
    [InlineData("doc", "a")]
    [InlineData(null, "button")]
    public void StopPropagation_ClickOnTheLinkOrAction_NeverRaisesOnRowClick(string? href, string tag)
    {
        var calls = new List<string>();
        var grid = RenderGridWithLink(stop: true, calls, href);

        grid.Find("tbody " + tag + ".lyra-link").Click();

        Assert.Equal(["link"], calls);
    }

    [Fact]
    public void StopPropagation_RegistersTheStopForTheKeyPress_SoTheRowNeverSeesIt()
    {
        var calls = new List<string>();
        var grid = RenderGridWithLink(stop: true, calls);
        var link = grid.Find("tbody a.lyra-link");

        Assert.True(link.HasAttribute("blazor:onclick:stopPropagation"));
        Assert.True(link.HasAttribute("blazor:onkeydown:stopPropagation"));
        // bUnit cannot dispatch a key event to an element without a key handler (the link has none), so the key is
        // raised on the row: it does act on Enter, which is why the stop registered on the link matters.
        grid.Find("tbody tr[data-lyra-row-index]").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        Assert.Equal(["row"], calls);
    }

    [Fact]
    public void WithoutStopPropagation_TheClickStillReachesTheRow_AndNoStopAttributeIsRendered()
    {
        var calls = new List<string>();
        var grid = RenderGridWithLink(stop: false, calls);
        var link = grid.Find("tbody a.lyra-link");

        Assert.False(link.HasAttribute("blazor:onclick:stopPropagation"));
        Assert.False(link.HasAttribute("blazor:onkeydown:stopPropagation"));
        link.Click();

        Assert.Equal(["link", "row"], calls);
    }

    [Fact]
    public void WithoutHref_RendersAButtonOfTheLinkLook_AndOnlyRunsOnClick()
    {
        var clicks = 0;
        var link = Render<LyraLink>(parameters => parameters
            .Add(component => component.OnClick, () => clicks++)
            .Add(component => component.Label, "Ouvrir")
            .AddChildContent("Ouvrir"));

        Assert.Empty(link.FindAll("a"));
        var button = link.Find("button");
        Assert.Equal("button", button.GetAttribute("type"));
        Assert.Contains("lyra-link", button.ClassList);
        Assert.Equal("Ouvrir", button.GetAttribute("aria-label"));
        Assert.False(button.HasAttribute("href"));

        button.Click();

        Assert.Equal(1, clicks);
    }

    [Fact]
    public void TheActionButton_DropsTheNativeButtonLook()
    {
        Assert.Contains(
            "button.lyra-link { appearance: none; background-color: transparent; border: 0; cursor: pointer; font: inherit; padding: 0; }",
            StylesheetSource.Read(),
            StringComparison.Ordinal);
    }
}
