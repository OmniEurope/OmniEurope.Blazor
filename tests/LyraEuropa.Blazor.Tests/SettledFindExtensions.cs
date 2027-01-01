using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;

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
    public static IElement Find<TComponent>(this IRenderedComponent<TComponent> component, string cssSelector)
        where TComponent : IComponent =>
        component.InvokeAsync(() => RenderedComponentExtensions.Find(component, cssSelector)).GetAwaiter().GetResult();

    public static TElement Find<TComponent, TElement>(this IRenderedComponent<TComponent> component, string cssSelector)
        where TComponent : IComponent
        where TElement : class, IElement =>
        component.InvokeAsync(() => RenderedComponentExtensions.Find<TComponent, TElement>(component, cssSelector)).GetAwaiter().GetResult();
}
