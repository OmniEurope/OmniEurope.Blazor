using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

public sealed class PresetTests : LyraBunitContext
{
    private sealed record Row(int Id);

    private static readonly Dictionary<string, object?> CompactGrid = new()
    {
        [nameof(LyraDataGrid<Row>.AllowSorting)] = true,
        // Against the default (rows alternate since 1.8.0), so the preset is seen to apply.
        [nameof(LyraDataGrid<Row>.AllowAlternatingRows)] = false,
        [nameof(LyraDataGrid<Row>.Density)] = LyraDensity.Compact,
    };

    private IRenderedComponent<LyraDataGrid<Row>> RenderGrid(Action<ComponentParameterCollectionBuilder<LyraDataGrid<Row>>>? extra = null) =>
        Render<LyraDataGrid<Row>>(parameters =>
        {
            parameters.Add(grid => grid.Items, new[] { new Row(1) });
            extra?.Invoke(parameters);
        });

    [Fact]
    public void DefaultPreset_OfAnOpenGenericGrid_AppliesToAnyItemType()
    {
        Services.AddLyraEuropaPreset(typeof(LyraDataGrid<>), "compact", CompactGrid, isDefault: true);

        var grid = RenderGrid().Instance;

        Assert.True(grid.AllowSorting);
        Assert.False(grid.AllowAlternatingRows);
        Assert.Equal(LyraDensity.Compact, grid.Density);
    }

    [Fact]
    public void ExplicitParameter_WinsOverThePreset_EvenAfterARerender()
    {
        Services.AddLyraEuropaPreset(typeof(LyraDataGrid<>), "compact", CompactGrid, isDefault: true);

        var rendered = RenderGrid(parameters => parameters.Add(grid => grid.AllowSorting, false));
        Assert.False(rendered.Instance.AllowSorting);
        Assert.False(rendered.Instance.AllowAlternatingRows);

        rendered.Render(parameters => parameters.Add(grid => grid.AllowSorting, false));
        Assert.False(rendered.Instance.AllowSorting);
        Assert.Equal(LyraDensity.Compact, rendered.Instance.Density);
    }

    [Fact]
    public void NamedPreset_IsTakenOnlyWhenAsked_AndNoneOptsOutOfTheDefault()
    {
        Services.AddLyraEuropaPreset(typeof(LyraDataGrid<>), "compact", CompactGrid, isDefault: true);
        Services.AddLyraEuropaPreset(typeof(LyraDataGrid<>), "sparse", new Dictionary<string, object?>
        {
            [nameof(LyraDataGrid<Row>.Density)] = LyraDensity.Comfortable,
        });

        var named = RenderGrid(parameters => parameters.Add(grid => grid.PresetName, "sparse")).Instance;
        var none = RenderGrid(parameters => parameters.Add(grid => grid.PresetName, LyraPresetRegistry.None)).Instance;

        Assert.Equal(LyraDensity.Comfortable, named.Density);
        Assert.True(named.AllowAlternatingRows);
        Assert.NotEqual(LyraDensity.Compact, none.Density);
        Assert.True(none.AllowAlternatingRows);
    }

    [Fact]
    public void UnknownPresetName_FailsLoudly_WithoutAnyRegistry()
    {
        var error = Assert.ThrowsAny<InvalidOperationException>(() =>
            RenderGrid(parameters => parameters.Add(grid => grid.PresetName, "missing")));
        Assert.Contains("'missing'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownPresetName_FailsLoudly_NextToRegisteredOnes()
    {
        Services.AddLyraEuropaPreset(typeof(LyraDataGrid<>), "compact", CompactGrid);
        var error = Assert.ThrowsAny<InvalidOperationException>(() =>
            RenderGrid(parameters => parameters.Add(grid => grid.PresetName, "missing")));
        Assert.Contains("LyraDataGrid", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void InputComponent_TakesItsDefaultPreset_UnderAnExplicitValue()
    {
        Services.AddLyraEuropaPreset(typeof(LyraTextBox), "hinted", new Dictionary<string, object?>
        {
            [nameof(LyraTextBox.Placeholder)] = "from preset",
        }, isDefault: true);

        var value = "a";
        var preset = Render<LyraTextBox>(parameters => parameters.Add(box => box.Value, value).Add(box => box.ValueExpression, () => value));
        var explicitValue = Render<LyraTextBox>(parameters => parameters
            .Add(box => box.Value, value)
            .Add(box => box.ValueExpression, () => value)
            .Add(box => box.Placeholder, "explicit"));

        Assert.Equal("from preset", preset.Find("input").GetAttribute("placeholder"));
        Assert.Equal("explicit", explicitValue.Find("input").GetAttribute("placeholder"));
    }

    [Fact]
    public void Registration_RejectsMistakesAtStartup()
    {
        var registry = new LyraPresetRegistry();
        Dictionary<string, object?> One(string parameter, object? value) => new() { [parameter] = value };

        Assert.Throws<ArgumentException>(() => registry.Add(typeof(LyraDataGrid<>), "x", One("NoSuchParameter", true)));
        Assert.Throws<ArgumentException>(() => registry.Add(typeof(LyraDataGrid<>), "x", One(nameof(LyraDataGrid<Row>.AllowSorting), "yes")));
        Assert.Throws<ArgumentException>(() => registry.Add(typeof(LyraDataGrid<>), "x", One(nameof(LyraDataGrid<Row>.AllowSorting), null)));
        Assert.Throws<ArgumentException>(() => registry.Add(typeof(LyraDataGrid<>), "x", One(nameof(LyraDataGrid<Row>.AdditionalAttributes), null)));
        Assert.Throws<ArgumentException>(() => registry.Add(typeof(LyraDataGrid<>), "x", One(nameof(LyraDataGrid<Row>.PresetName), "y")));
        Assert.Throws<ArgumentException>(() => registry.Add(typeof(LyraDataGrid<Row>), "x", CompactGrid));
        Assert.Throws<ArgumentException>(() => registry.Add(typeof(PresetTests), "x", CompactGrid));
        Assert.Throws<ArgumentException>(() => registry.Add(typeof(LyraDataGrid<>), LyraPresetRegistry.None, CompactGrid));

        registry.Add(typeof(LyraDataGrid<>), "compact", CompactGrid, isDefault: true);
        Assert.Throws<ArgumentException>(() => registry.Add(typeof(LyraDataGrid<>), "compact", CompactGrid));
        Assert.Throws<ArgumentException>(() => registry.Add(typeof(LyraDataGrid<>), "other", CompactGrid, isDefault: true));
    }

    [Fact]
    public void Registration_RejectsAValueThatNoItemTypeCanFit()
    {
        // Items is an IReadOnlyList<TItem>: a string fits no grid, whatever its item type
        // (audit RCL-PRESET-001, it used to pass and fail every page at render).
        var registry = new LyraPresetRegistry();

        var error = Assert.Throws<ArgumentException>(() => registry.Add(typeof(LyraDataGrid<>), "bad",
            new Dictionary<string, object?> { [nameof(LyraDataGrid<Row>.Items)] = "texte" }));
        Assert.Contains("String", error.Message, StringComparison.Ordinal);

        // A list fits some grid and a null fits any: both wait for the closed type.
        registry.Add(typeof(LyraDataGrid<>), "list", new Dictionary<string, object?> { [nameof(LyraDataGrid<Row>.Items)] = new[] { 1, 2 } });
        registry.Add(typeof(LyraDataGrid<>), "unset", new Dictionary<string, object?> { [nameof(LyraDataGrid<Row>.Items)] = null });
    }

    [Fact]
    public void GenericValueOfTheWrongItemType_FailsAtRender_NamingThePreset()
    {
        Services.AddLyraEuropaPreset(typeof(LyraDataGrid<>), "numbers", new Dictionary<string, object?>
        {
            [nameof(LyraDataGrid<Row>.Items)] = new[] { 1, 2 },
        });

        var error = Assert.ThrowsAny<InvalidOperationException>(() =>
            Render<LyraDataGrid<Row>>(parameters => parameters.Add(grid => grid.PresetName, "numbers")));

        Assert.Contains("'numbers'", error.Message, StringComparison.Ordinal);
        Assert.Contains("'Items'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BareGenericValue_FitsTheClosedTypeOrFailsAtRender()
    {
        Services.AddLyraEuropaPreset(typeof(LyraStatusBadge<>), "word", new Dictionary<string, object?>
        {
            [nameof(LyraStatusBadge<int>.Value)] = "actif",
        });
        Services.AddLyraEuropaPreset(typeof(LyraStatusBadge<>), "empty", new Dictionary<string, object?>
        {
            [nameof(LyraStatusBadge<int>.Value)] = null,
        });

        Assert.Equal("actif", Render<LyraStatusBadge<string>>(parameters => parameters.Add(badge => badge.PresetName, "word").Add(badge => badge.Map, new LyraStatusMap<string>())).Instance.Value);
        var wrong = Assert.ThrowsAny<InvalidOperationException>(() =>
            Render<LyraStatusBadge<int>>(parameters => parameters.Add(badge => badge.PresetName, "word").Add(badge => badge.Map, new LyraStatusMap<int>())));
        Assert.Contains("a String", wrong.Message, StringComparison.Ordinal);
        var empty = Assert.ThrowsAny<InvalidOperationException>(() =>
            Render<LyraStatusBadge<int>>(parameters => parameters.Add(badge => badge.PresetName, "empty").Add(badge => badge.Map, new LyraStatusMap<int>())));
        Assert.Contains("gives 'Value' null", empty.Message, StringComparison.Ordinal);
    }
}
