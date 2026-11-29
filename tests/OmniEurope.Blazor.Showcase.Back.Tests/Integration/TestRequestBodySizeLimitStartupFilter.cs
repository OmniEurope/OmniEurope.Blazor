using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace OmniEurope.Blazor.Showcase.Back.Tests.Integration;

/// <summary>
/// Gives the test host the request body size limit Kestrel enforces in production. The test host offers no
/// <see cref="IHttpMaxRequestBodySizeFeature"/>, so every <c>[RequestSizeLimit]</c> action logged "A request body
/// size limit could not be applied" and its limit was never enforced in the integration tests. This feature
/// enforces it as Kestrel does: reading past the limit throws a 413 <see cref="BadHttpRequestException"/>.
/// </summary>
internal sealed class TestRequestBodySizeLimitStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
        app =>
        {
            app.Use(async (context, nextDelegate) =>
            {
                if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is null)
                {
                    var limited = new SizeLimitedRequestBody(context.Request.Body);
                    context.Request.Body = limited;
                    context.Features.Set<IHttpMaxRequestBodySizeFeature>(limited);
                }

                await nextDelegate().ConfigureAwait(false);
            });
            next(app);
        };

    /// <summary>The request body, counted as it is read against the limit the endpoint set before the first read.</summary>
    private sealed class SizeLimitedRequestBody(Stream inner) : Stream, IHttpMaxRequestBodySizeFeature
    {
        private long _read;
        private bool _started;

        // As in Kestrel: the limit can no longer change once the body has started to be read.
        public bool IsReadOnly => _started;

        public long? MaxRequestBodySize { get; set; }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => _read; set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            Count(await inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false));

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        private int Count(int bytes)
        {
            _started = true;
            _read += bytes;
            if (MaxRequestBodySize is { } max && _read > max)
            {
                throw new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge);
            }

            return bytes;
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
