using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

public sealed class PublicApiBoundaryTests
{
    [Fact]
    public void CascadingCoordinationTypes_AreNotPublicApi()
    {
        var assembly = typeof(LyraDataGrid<>).Assembly;
        var names = new[]
        {
            "LyraEuropa.Blazor.Components.LyraDataGridColumnDefinition`1",
            "LyraEuropa.Blazor.Components.LyraDataGridContext`1",
            "LyraEuropa.Blazor.Components.LyraTabsContext",
            "LyraEuropa.Blazor.Components.LyraStepsContext",
            "LyraEuropa.Blazor.Components.LyraTreeContext`1"
        };

        foreach (var name in names)
        {
            var type = assembly.GetType(name);
            Assert.NotNull(type);
            Assert.False(type!.IsPublic, name);
        }
    }
}
