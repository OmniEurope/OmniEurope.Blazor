using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Components that derive the ids of their ARIA references from their own id: without one, each
/// instance generates its own, so two of them on a page never point at each other's content. An id
/// given by the consumer is still used as it is.
/// </summary>
public sealed class GeneratedFallbackIdTests : LyraBunitContext
{
    [Fact]
    public void Tooltip_WithoutId_DescribesItsTriggerByItsOwnContent()
    {
        var first = Render<LyraTooltip>(parameters => parameters.Add(component => component.Text, "Un").AddChildContent("A"));
        var second = Render<LyraTooltip>(parameters => parameters.Add(component => component.Text, "Deux").AddChildContent("B"));

        var firstId = first.Find("[role=tooltip]").Id;
        Assert.NotEqual(firstId, second.Find("[role=tooltip]").Id);
        Assert.Equal(firstId, first.Find(".lyra-tooltip__trigger").GetAttribute("aria-describedby"));
    }

    [Fact]
    public void Chart_WithoutId_IsNamedByItsLabel_AndDescribedByItsOwnDescription()
    {
        var first = Render<LyraChart>(parameters => parameters.Add(component => component.Label, "Ventes").Add(component => component.Description, "Par mois"));
        var second = Render<LyraChart>(parameters => parameters.Add(component => component.Label, "Achats").Add(component => component.Description, "Par mois"));

        var description = first.Find("svg desc").Id;
        Assert.NotEqual(description, second.Find("svg desc").Id);
        Assert.Equal("Ventes", first.Find("svg").GetAttribute("aria-label"));
        Assert.Equal(description, first.Find("svg").GetAttribute("aria-describedby"));
    }

    [Fact]
    public void StepsItem_WithoutId_ControlsItsOwnPanelInEachGroup()
    {
        var first = Render<LyraSteps>(parameters => parameters.AddChildContent<LyraStepsItem>(Step));
        var second = Render<LyraSteps>(parameters => parameters.AddChildContent<LyraStepsItem>(Step));

        var button = first.Find(".lyra-steps__button");
        Assert.NotEqual(button.Id, second.Find(".lyra-steps__button").Id);
        Assert.Equal(first.Find(".lyra-steps__panel").Id, button.GetAttribute("aria-controls"));
        Assert.Equal(button.Id, first.Find(".lyra-steps__panel").GetAttribute("aria-labelledby"));
    }

    [Fact]
    public void TabsItem_WithoutId_ControlsItsOwnPanelInEachGroupAcrossBothPasses()
    {
        var first = Render<LyraTabs>(parameters => parameters.Add(component => component.ChildContent, Tab));
        var second = Render<LyraTabs>(parameters => parameters.Add(component => component.ChildContent, Tab));

        var tab = first.Find(".lyra-tabs__tab");
        Assert.NotEqual(tab.Id, second.Find(".lyra-tabs__tab").Id);
        // The strip and the panels are two renders of the item: both must derive the same ids.
        Assert.Equal(first.Find(".lyra-tabs__panel").Id, tab.GetAttribute("aria-controls"));
        Assert.Equal(tab.Id, first.Find(".lyra-tabs__panel").GetAttribute("aria-labelledby"));
    }

    [Fact]
    public void TabsItem_WithAnId_KeepsIt()
    {
        var tabs = Render<LyraTabs>(parameters => parameters.Add(component => component.ChildContent, builder =>
        {
            builder.OpenComponent<LyraTabsItem>(0);
            builder.AddAttribute(1, nameof(LyraTabsItem.Id), "general");
            builder.AddAttribute(2, nameof(LyraTabsItem.Title), "Général");
            builder.CloseComponent();
        }));

        Assert.Equal("general-tab", tabs.Find(".lyra-tabs__tab").Id);
        Assert.Equal("general-panel", tabs.Find(".lyra-tabs__panel").Id);
    }

    [Fact]
    public void RadioButtonList_WithoutNameOrId_DoesNotShareItsGroupWithAnotherBoundToTheSameField()
    {
        var model = new Choice();
        var first = Render<LyraRadioButtonList<string>>(parameters => Radio(parameters, model));
        var second = Render<LyraRadioButtonList<string>>(parameters => Radio(parameters, new Choice()));

        Assert.NotEqual(first.Find("input[type=radio]").GetAttribute("name"), second.Find("input[type=radio]").GetAttribute("name"));
        Assert.Single(first.FindAll("input[type=radio]").Select(radio => radio.GetAttribute("name")).Distinct());
    }

    private static void Step(ComponentParameterCollectionBuilder<LyraStepsItem> step) => step
        .Add(component => component.Index, 0)
        .Add(component => component.Title, "Un");

    private static void Tab(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
    {
        builder.OpenComponent<LyraTabsItem>(0);
        builder.AddAttribute(1, nameof(LyraTabsItem.Title), "Un");
        builder.CloseComponent();
    }

    private static void Radio(ComponentParameterCollectionBuilder<LyraRadioButtonList<string>> parameters, Choice model) => parameters
        .Add(component => component.Options, [new LyraOption<string>("a", "A"), new LyraOption<string>("b", "B")])
        .Add(component => component.Value, model.Plan)
        .Add(component => component.ValueExpression, () => model.Plan);

    private sealed class Choice
    {
        public string Plan { get; set; } = "a";
    }
}
