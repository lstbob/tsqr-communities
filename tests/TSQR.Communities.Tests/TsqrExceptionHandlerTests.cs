using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using TSQR.Common.WebApi;
using TSQR.Communities.Domain;

namespace TSQR.Communities.Tests;

public sealed class TsqrExceptionHandlerTests
{
    [Fact]
    public async Task TryHandleAsync_MapsConcurrencyConflictTo409ProblemDetails()
    {
        var handler = new TsqrExceptionHandler(NullLogger<TsqrExceptionHandler>.Instance);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(
            context,
            new ConcurrencyConflictException("Communities"),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Contains("Concurrency conflict", body);
        Assert.Contains("Communities", body);
        Assert.Contains("traceId", body);
    }

    [Fact]
    public async Task TryHandleAsync_MapsUnexpectedErrorTo500ProblemDetails()
    {
        var handler = new TsqrExceptionHandler(NullLogger<TsqrExceptionHandler>.Instance);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(
            context,
            new InvalidOperationException("boom"),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Contains("Internal Server Error", body);
        Assert.Contains("traceId", body);
    }
}
