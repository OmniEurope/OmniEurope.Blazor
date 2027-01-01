using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The events and the <c>InvokeAsync</c> of bUnit, which return once the work has started and run up to its first real
/// wait, and its <c>WaitFor</c> methods, which return once the work that met the condition has run up to there too. They
/// stand before bUnit's for every test of this namespace, as <see cref="SettledFindExtensions"/> does.
/// </summary>
/// <remarks>
/// bUnit hands the event to the dispatcher and returns. When the dispatcher is busy on another thread (the end of a load,
/// a timer, a render), the event only waits in its queue: the line after <c>Click()</c> then reads a state the handler has
/// not touched yet. On an idle dispatcher the handler runs at once, so the same test passes nearly always. Here the
/// caller waits for its turn. In the same way bUnit checks a condition at each render, in the middle of the work that
/// causes it: what that work does after the render is not done yet when the wait returns. What the handler awaits is
/// still not waited for: that needs <c>WaitForAssertion</c>.
/// <see cref="SettledDispatchTests"/> fails when a test uses an event of bUnit that has no twin here.
/// </remarks>
internal static class SettledDispatchExtensions
{
    public static void Blur(this IElement element, FocusEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.Blur(element, eventArgs!));

    public static Task BlurAsync(this IElement element, FocusEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.BlurAsync(element, eventArgs!));

    public static void Change(this IElement element, ChangeEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.Change(element, eventArgs!));

    public static void Change<T>(this IElement element, T value) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.Change(element, value));

    public static Task ChangeAsync(this IElement element, ChangeEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.ChangeAsync(element, eventArgs!));

    public static void Click(this IElement element, MouseEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.Click(element, eventArgs!));

    public static Task ClickAsync(this IElement element, MouseEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.ClickAsync(element, eventArgs!));

    public static void ContextMenu(this IElement element, MouseEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.ContextMenu(element, eventArgs!));

    public static void DoubleClick(this IElement element, MouseEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.DoubleClick(element, eventArgs!));

    public static void DragEnd(this IElement element, DragEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.DragEnd(element, eventArgs!));

    public static void DragEnter(this IElement element, DragEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.DragEnter(element, eventArgs!));

    public static void DragLeave(this IElement element, DragEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.DragLeave(element, eventArgs!));

    public static void DragStart(this IElement element, DragEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.DragStart(element, eventArgs!));

    public static void Drop(this IElement element, DragEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.Drop(element, eventArgs!));

    public static void Focus(this IElement element, FocusEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.Focus(element, eventArgs!));

    public static Task FocusAsync(this IElement element, FocusEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.FocusAsync(element, eventArgs!));

    public static void FocusIn(this IElement element, FocusEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.FocusIn(element, eventArgs!));

    public static void FocusOut(this IElement element, FocusEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.FocusOut(element, eventArgs!));

    public static void Input(this IElement element, ChangeEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.Input(element, eventArgs!));

    public static void Input<T>(this IElement element, T value) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.Input(element, value));

    public static Task InputAsync(this IElement element, ChangeEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.InputAsync(element, eventArgs!));

    public static Task InputAsync<T>(this IElement element, T value) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.InputAsync(element, value));

    public static void KeyDown(this IElement element, KeyboardEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.KeyDown(element, eventArgs!));

    public static void KeyDown(this IElement element, Key key, bool repeat = false, string? type = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.KeyDown(element, key, repeat, type));

    public static Task KeyDownAsync(this IElement element, KeyboardEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.KeyDownAsync(element, eventArgs!));

    public static void KeyUp(this IElement element, KeyboardEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.KeyUp(element, eventArgs!));

    public static void KeyUp(this IElement element, Key key, bool repeat = false, string? type = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.KeyUp(element, key, repeat, type));

    public static Task KeyUpAsync(this IElement element, KeyboardEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.KeyUpAsync(element, eventArgs!));

    public static void MouseDown(this IElement element, MouseEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.MouseDown(element, eventArgs!));

    public static void MouseEnter(this IElement element, MouseEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.MouseEnter(element, eventArgs!));

    public static void MouseLeave(this IElement element, MouseEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.MouseLeave(element, eventArgs!));

    public static void PointerEnter(this IElement element, PointerEventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.PointerEnter(element, eventArgs!));

    public static void Submit(this IElement element, EventArgs? eventArgs = null) =>
        InOneTurn(element, () => EventHandlerDispatchExtensions.Submit(element, eventArgs!));

    public static void TriggerEvent(this IElement element, string eventName, EventArgs eventArgs) =>
        InOneTurn(element, () => TriggerEventDispatchExtensions.TriggerEvent(element, eventName, eventArgs));

    public static Task TriggerEventAsync(this IElement element, string eventName, EventArgs eventArgs) =>
        InOneTurn(element, () => TriggerEventDispatchExtensions.TriggerEventAsync(element, eventName, eventArgs));

    public static Task InvokeAsync<TComponent>(this IRenderedComponent<TComponent> component, Action work)
        where TComponent : IComponent =>
        InOneTurn(component.Services.GetRequiredService<BunitContext>(), () => RenderedComponentInvokeAsyncExtensions.InvokeAsync(component, work));

    public static Task InvokeAsync<TComponent>(this IRenderedComponent<TComponent> component, Func<Task> work)
        where TComponent : IComponent =>
        InOneTurn(component.Services.GetRequiredService<BunitContext>(), () => RenderedComponentInvokeAsyncExtensions.InvokeAsync(component, work));

    public static Task<T> InvokeAsync<TComponent, T>(this IRenderedComponent<TComponent> component, Func<T> work)
        where TComponent : IComponent =>
        InOneTurn(component.Services.GetRequiredService<BunitContext>(), () => RenderedComponentInvokeAsyncExtensions.InvokeAsync(component, work));

    public static Task<T> InvokeAsync<TComponent, T>(this IRenderedComponent<TComponent> component, Func<Task<T>> work)
        where TComponent : IComponent =>
        InOneTurn(component.Services.GetRequiredService<BunitContext>(), () => RenderedComponentInvokeAsyncExtensions.InvokeAsync(component, work));

    public static void WaitForAssertion<TComponent>(this IRenderedComponent<TComponent> component, Action assertion, TimeSpan? timeout = null)
        where TComponent : IComponent
    {
        RenderedComponentWaitForHelperExtensions.WaitForAssertion(component, assertion, timeout);
        EndOfTurnAsync(component).GetAwaiter().GetResult();
    }

    public static async Task WaitForAssertionAsync<TComponent>(this IRenderedComponent<TComponent> component, Action assertion, TimeSpan? timeout = null)
        where TComponent : IComponent
    {
        await RenderedComponentWaitForHelperExtensions.WaitForAssertionAsync(component, assertion, timeout);
        await EndOfTurnAsync(component);
    }

    public static IElement WaitForElement<TComponent>(this IRenderedComponent<TComponent> component, string cssSelector)
        where TComponent : IComponent
    {
        RenderedComponentWaitForHelperExtensions.WaitForElement(component, cssSelector);
        return component.Find(cssSelector);
    }

    public static IReadOnlyList<IElement> WaitForElements<TComponent>(this IRenderedComponent<TComponent> component, string cssSelector)
        where TComponent : IComponent
    {
        RenderedComponentWaitForHelperExtensions.WaitForElements(component, cssSelector);
        return InOneTurn(component.Services.GetRequiredService<BunitContext>(), () => component.FindAll(cssSelector));
    }

    private static Task EndOfTurnAsync<TComponent>(IRenderedComponent<TComponent> component)
        where TComponent : IComponent =>
        component.Services.GetRequiredService<BunitContext>().Renderer.Dispatcher.InvokeAsync(static () => { });

    private static void InOneTurn(IElement element, Action raise) =>
        InOneTurn(element, () =>
        {
            raise();
            return Task.CompletedTask;
        });

    private static TResult InOneTurn<TResult>(IElement element, Func<TResult> raise)
    {
        // An element the renderer did not make has no context: bUnit says so itself.
        var context = SettledFindExtensions.ContextOf(element);
        return context is null ? raise() : InOneTurn(context, raise);
    }

    private static TResult InOneTurn<TResult>(BunitContext context, Func<TResult> work)
    {
        var result = default(TResult)!;
        context.Renderer.Dispatcher.InvokeAsync(() => { result = work(); }).GetAwaiter().GetResult();
        return result;
    }
}
