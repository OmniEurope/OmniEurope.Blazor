using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using System.Runtime.CompilerServices;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The <c>Find</c> of bUnit, run in one turn of the dispatcher. It stands before bUnit's for every test of this
/// namespace, which is what a test calls without asking for it.
/// </summary>
/// <remarks>
/// bUnit reads the markup, then starts following the renders so that the element stays the current one. A render that
/// ends between the two (a validation delay, any timer) is missed: the element keeps the former event handler for good,
/// and the event raised on it throws <c>UnknownEventHandlerIdException</c>. Renders run on the dispatcher, so none fits
/// between the two here; after them, bUnit finds the element again by itself. The elements of <c>FindAll</c> follow no
/// render at all, here as in bUnit.
/// </remarks>
internal static class SettledFindExtensions
{
    private static readonly ConditionalWeakTable<IElement, BunitContext> Contexts = [];

    public static IElement Find<TComponent>(this IRenderedComponent<TComponent> component, string cssSelector)
        where TComponent : IComponent =>
        Remember(component, component.InvokeAsync(() => RenderedComponentExtensions.Find(component, cssSelector)).GetAwaiter().GetResult());

    public static TElement Find<TComponent, TElement>(this IRenderedComponent<TComponent> component, string cssSelector)
        where TComponent : IComponent
        where TElement : class, IElement =>
        Remember(component, component.InvokeAsync(() => RenderedComponentExtensions.Find<TComponent, TElement>(component, cssSelector)).GetAwaiter().GetResult());

    /// <summary>
    /// The context an element was rendered in. It is never read from an element <c>Find</c> gave: reading anything of it
    /// searches it again after a render, and off the dispatcher another render can then escape it, as described above.
    /// </summary>
    internal static BunitContext? ContextOf(IElement element) =>
        Contexts.TryGetValue(element, out var context) ? context : element.Owner?.Context.GetService<BunitContext>();

    private static TElement Remember<TComponent, TElement>(IRenderedComponent<TComponent> component, TElement element)
        where TComponent : IComponent
        where TElement : class, IElement
    {
        Contexts.AddOrUpdate(element, component.Services.GetRequiredService<BunitContext>());
        return element;
    }
}
