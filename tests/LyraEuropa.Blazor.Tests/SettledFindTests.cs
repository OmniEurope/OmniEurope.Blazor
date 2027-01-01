using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A validator with a delay renders every field of its form once the delay is over, on its own. Here that render is held
/// until <c>Find</c> has read the markup and not yet returned, the one moment it can escape the element found.
/// </summary>
public sealed class SettledFindTests : LyraBunitContext
{
    [Theory]
    [InlineData("#name")]
    [InlineData("#password")]
    [InlineData("#notes")]
    public async Task Find_ReturnsAFieldThatTakesTheInput_WhenAValidationRendersItMeanwhile(string field)
    {
        var form = Render<FormTestHost>();
        var former = form.Find(field).GetAttribute("blazor:oninput");
        var gate = new RenderWhileReading<FormTestHost>(form, form.Instance.EditContext.NotifyValidationStateChanged);

        var found = gate.Find(field);
        await gate.Rendered;

        // The render did give the field another handler: without it, this test would prove nothing.
        Assert.NotEqual(former, form.Find(field).GetAttribute("blazor:oninput"));
        found.Input("typed");
        Assert.Equal("typed", form.Find(field).GetAttribute("value"));
    }

    [Fact]
    public void Find_StillSaysWhichSelectorFoundNothing() =>
        Assert.Contains("#missing", Assert.Throws<ElementNotFoundException>(() => Render<FormTestHost>().Find("#missing")).Message, StringComparison.Ordinal);

    /// <summary>A rendered component whose markup, once read, is rendered again before the reader goes on.</summary>
    private sealed class RenderWhileReading<TComponent>(IRenderedComponent<TComponent> inner, Action render) : IRenderedComponent<TComponent>
        where TComponent : IComponent
    {
        private bool _held = true;

        public Task Rendered { get; private set; } = Task.CompletedTask;

        public INodeList Nodes
        {
            get
            {
                var nodes = inner.Nodes;
                if (_held)
                {
                    _held = false;
                    // From another thread, as the end of a delay. A reader that holds the dispatcher makes it wait.
                    Rendered = Task.Run(() => inner.InvokeAsync(render));
                    if (!inner.Services.GetRequiredService<BunitContext>().Renderer.Dispatcher.CheckAccess())
                    {
                        Rendered.GetAwaiter().GetResult();
                    }
                }

                return nodes;
            }
        }

        public event EventHandler? OnAfterRender { add => inner.OnAfterRender += value; remove => inner.OnAfterRender -= value; }

        public event EventHandler? OnMarkupUpdated { add => inner.OnMarkupUpdated += value; remove => inner.OnMarkupUpdated -= value; }

        public TComponent Instance => inner.Instance;

        public string Markup => inner.Markup;

        public int ComponentId => inner.ComponentId;

        public bool IsDisposed => inner.IsDisposed;

        public int RenderCount => inner.RenderCount;

        public IServiceProvider Services => inner.Services;

        public void Dispose() => inner.Dispose();
    }
}
