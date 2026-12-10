using Bunit;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>Renders a multiple upload over a fixed list of files, for the upload test classes that only read what it shows.</summary>
internal static class UploadRendering
{
    /// <summary>
    /// Renders a multiple upload holding <paramref name="files"/>. It is not a two-way binding: the upload is given a
    /// <c>FilesChanged</c> callback so it behaves as a bound upload, but a list it reports is dropped and never rendered
    /// back, so a test that adds or removes files must bind them itself.
    /// </summary>
    public static IRenderedComponent<OmniUpload> RenderMultipleUpload(this BunitContext context, IReadOnlyList<OmniUploadFile> files) =>
        context.Render<OmniUpload>(parameters => parameters
            .Add(component => component.Multiple, true)
            .Add(component => component.Files, files)
            .Add(component => component.FilesChanged, _ => { }));

    /// <summary>
    /// Renders a multiple upload bound to <paramref name="files"/>: each list it reports goes to <paramref name="filesChanged"/>,
    /// each removal to <paramref name="onRemove"/>, and the files it sends to <paramref name="upload"/> when one is given.
    /// </summary>
    public static IRenderedComponent<OmniUpload> RenderRemovableUpload(this BunitContext context, IReadOnlyList<OmniUploadFile> files,
        Action<IReadOnlyList<OmniUploadFile>> filesChanged, Action<OmniUploadFile> onRemove, Func<OmniUploadRequest, Task>? upload = null) =>
        context.Render<OmniUpload>(parameters =>
        {
            parameters
                .Add(component => component.Multiple, true)
                .Add(component => component.Files, files)
                .Add(component => component.FilesChanged, filesChanged)
                .Add(component => component.OnFileRemove, onRemove);
            if (upload is not null)
            {
                parameters.Add(component => component.Upload, upload);
            }
        });
}
