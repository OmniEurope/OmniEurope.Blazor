using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

public partial class DynamicDataGridTestHost
{
    public bool ShowNameColumn { get; private set; } = true;
    public List<LyraDataGridLoadRequest> Requests { get; } = [];

    public void RemoveNameColumn()
    {
        ShowNameColumn = false;
        StateHasChanged();
    }

    private Task<LyraDataGridResult<DynamicDataGridRow>> LoadAsync(LyraDataGridLoadRequest request)
    {
        Requests.Add(request);
        return Task.FromResult(new LyraDataGridResult<DynamicDataGridRow>([new(1, "Alice", 30)], 1));
    }
}
