using System.Linq.Expressions;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The logger of <see cref="LyraComponentBase"/>: the host's logging under the component's type name, and nothing at all
/// when the host registered no logging.
/// </summary>
public sealed class ComponentLogTests : LyraBunitContext
{
    [Fact]
    public void Log_WritesToTheHostLogging_UnderTheComponentTypeName()
    {
        var factory = new CategoryRecordingFactory();
        Services.AddSingleton<ILoggerFactory>(factory);
        ILogger? seen = null;

        Render<LogProbe>(parameters => parameters.Add(p => p.Report, logger => seen = logger));

        Assert.NotNull(seen);
        Assert.NotSame(NullLogger.Instance, seen);
        Assert.Contains(factory.Categories, category => category.EndsWith(nameof(LogProbe), StringComparison.Ordinal));
    }

    [Fact]
    public async Task Log_WithoutHostLogging_IsTheNullLogger()
    {
        await using var services = new ServiceCollection()
            .AddSingleton<IStringLocalizer<AppStrings>, KeyLocalizer>()
            .BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        ILogger? seen = null;
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            [nameof(LogProbe.Report)] = (Action<ILogger>)(logger => seen = logger),
        });

        await renderer.Dispatcher.InvokeAsync(() => renderer.RenderComponentAsync<LogProbe>(parameters));

        Assert.Same(NullLogger.Instance, seen);
    }

    [Fact]
    public async Task TheLogOfAnInputControl_WithoutHostLogging_IsTheNullLogger()
    {
        await using var services = new ServiceCollection()
            .AddSingleton<IStringLocalizer<AppStrings>, KeyLocalizer>()
            .BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        ILogger? seen = null;
        var bound = "";
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            [nameof(InputLogProbe.Report)] = (Action<ILogger>)(logger => seen = logger),
            [nameof(InputLogProbe.ValueExpression)] = (Expression<Func<string>>)(() => bound),
        });

        await renderer.Dispatcher.InvokeAsync(() => renderer.RenderComponentAsync<InputLogProbe>(parameters));

        Assert.Same(NullLogger.Instance, seen);
    }

    private sealed class InputLogProbe : LyraInputBase<string>
    {
        [Parameter]
        public Action<ILogger>? Report { get; set; }

        protected override void OnInitialized() => Report?.Invoke(Log);

        protected override bool TryParseValueFromString(string? value, out string result, out string validationErrorMessage) =>
            throw new NotSupportedException("The probe only reads the logger; it parses nothing.");
    }

    private sealed class LogProbe : LyraComponentBase
    {
        [Parameter]
        public Action<ILogger>? Report { get; set; }

        protected override void OnInitialized() => Report?.Invoke(Log);
    }

    private sealed class CategoryRecordingFactory : ILoggerFactory
    {
        public List<string> Categories { get; } = [];

        public ILogger CreateLogger(string categoryName)
        {
            Categories.Add(categoryName);
            return new CategoryLogger();
        }

        public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException();

        public void Dispose() => Categories.Clear();
    }

    private sealed class CategoryLogger : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => false;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => throw new NotSupportedException("The probe only reads the logger; it never writes.");
    }

    private sealed class KeyLocalizer : IStringLocalizer<AppStrings>
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] => new(name, name);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
