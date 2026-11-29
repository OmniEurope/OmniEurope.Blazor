using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OmniEurope.Blazor.Showcase.Back.Exceptions;
using OmniEurope.Blazor.Showcase.Back.Middleware;

namespace OmniEurope.Blazor.Showcase.Back.Tests.Middleware;

/// <summary>The level each refusal is logged at: a 4xx is an answer, a full showcase a warning, a fault an error.</summary>
public sealed class ErrorHandlingMiddlewareTests
{
    public static TheoryData<Exception, int, LogLevel> Refusals => new()
    {
        { new BadRequestException("bad"), StatusCodes.Status400BadRequest, LogLevel.Information },
        { new ConflictException("conflict"), StatusCodes.Status409Conflict, LogLevel.Information },
        { new BadHttpRequestException("too large", StatusCodes.Status413PayloadTooLarge), StatusCodes.Status413PayloadTooLarge, LogLevel.Information },
        { new QuotaExceededException("quota"), StatusCodes.Status422UnprocessableEntity, LogLevel.Information },
        { new TooManyRequestsException("slow down"), StatusCodes.Status429TooManyRequests, LogLevel.Information },
        { new CapacityReachedException("full"), StatusCodes.Status503ServiceUnavailable, LogLevel.Warning },
        { new InvalidOperationException("fault"), StatusCodes.Status500InternalServerError, LogLevel.Error },
    };

    [Theory]
    [MemberData(nameof(Refusals))]
    public async Task ARefusal_IsLoggedOnce_AtTheLevelOfItsStatus(Exception exception, int status, LogLevel level)
    {
        using var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var logger = new RecordingLogger();
        var middleware = new ErrorHandlingMiddleware(_ => throw exception, logger, services.GetRequiredService<IProblemDetailsService>());
        var context = new DefaultHttpContext { RequestServices = services };
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(status, context.Response.StatusCode);
        Assert.Equal(level, Assert.Single(logger.Levels));
    }

    private sealed class RecordingLogger : ILogger<ErrorHandlingMiddleware>
    {
        public List<LogLevel> Levels { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Levels.Add(logLevel);
    }
}
