using System.Collections.Concurrent;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A page that stops answering, as the former page of a WebView host does once it is reloaded: from
/// <see cref="GoSilent"/> on, every import, call and module release stays pending, with no failure, until
/// <see cref="AnswerAll"/>. Before that each import gives its own module and each call answers at once.
/// </summary>
internal sealed class SilentPage : ForwardingJSRuntime
{
    private readonly TaskCompletionSource _answers = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ConcurrentQueue<SilentModule> _modules = new();
    private volatile bool _silent;
    private int _pending;

    /// <summary>The function whose call silences the page: that call and every later one stay pending.</summary>
    public string? SilentFrom { get; init; }

    /// <summary>How many calls were made to the page since it went silent.</summary>
    public int Pending => Volatile.Read(ref _pending);

    /// <summary>The modules the page gave, late ones included.</summary>
    public IReadOnlyCollection<SilentModule> Modules => _modules;

    public void GoSilent() => _silent = true;

    /// <summary>The page answers after all: what it held, then every call at once.</summary>
    public void AnswerAll()
    {
        _silent = false;
        _answers.TrySetResult();
    }

    public override async ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        await AnswerAsync(identifier);
        if (identifier != "import")
        {
            return default!;
        }

        var module = new SilentModule(this);
        _modules.Enqueue(module);
        return (TValue)(object)module;
    }

    private Task AnswerAsync(string identifier)
    {
        if (identifier == SilentFrom && !_answers.Task.IsCompleted)
        {
            _silent = true;
        }

        if (!_silent)
        {
            return Task.CompletedTask;
        }

        Interlocked.Increment(ref _pending);
        return _answers.Task;
    }

    internal sealed class SilentModule(SilentPage page) : ForwardingJSObjectReference
    {
        /// <summary>Completes once the page released the module.</summary>
        public TaskCompletionSource Released { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask DisposeAsync()
        {
            await page.AnswerAsync("dispose");
            Released.TrySetResult();
        }

        public override async ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            await page.AnswerAsync(identifier);
            // The checks of the scripts (Monaco loaded, editor mounted) are answered yes.
            return typeof(TValue) == typeof(bool) ? (TValue)(object)true : default!;
        }
    }
}
