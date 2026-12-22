using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using StangaNetLib.AspNetCore.Http;
using StangaNetLib.Core.Common;
using StangaNetLib.Observability.Correlation;

namespace StangaNetLib.AspNetCore.Tests;

public sealed class ResultHttpExtensionsTests
{
    [Theory]
    [InlineData(ErrorType.Validation, 400)]
    [InlineData(ErrorType.Unauthorized, 401)]
    [InlineData(ErrorType.Forbidden, 403)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    [InlineData(ErrorType.Internal, 500)]
    [InlineData(ErrorType.None, 500)]
    public async Task Failure_MapsErrorTypeToStatusCode(ErrorType type, int status)
    {
        var (response, body) = await ExecuteAsync(Result.Failure(new Error("X.Code", "Something.", type)).ToHttpResult());

        response.StatusCode.Should().Be(status);
        response.ContentType.Should().Be("application/problem+json");
        body.GetProperty("status").GetInt32().Should().Be(status);
    }

    [Fact]
    public async Task Failure_WritesRfc9457BodyWithCodeCorrelationIdAndErrors()
    {
        var error = new Error("Document.TooLarge", "The file is too large.", ErrorType.Validation);

        var (_, body) = await ExecuteAsync(Result<int>.Failure(error).ToHttpResult(), correlationId: "abc123");

        body.GetProperty("type").GetString().Should().Be("https://tools.ietf.org/html/rfc9110#section-15.5.1");
        body.GetProperty("title").GetString().Should().Be("Bad Request");
        body.GetProperty("detail").GetString().Should().Be("The file is too large.");
        body.GetProperty("code").GetString().Should().Be("Document.TooLarge");
        body.GetProperty("correlationId").GetString().Should().Be("abc123");
        var item = body.GetProperty("errors").EnumerateArray().Should().ContainSingle().Subject;
        item.GetProperty("code").GetString().Should().Be("Document.TooLarge");
        item.GetProperty("description").GetString().Should().Be("The file is too large.");
        item.GetProperty("type").GetString().Should().Be("Validation");
        body.TryGetProperty("details", out _).Should().BeFalse();
    }

    [Fact]
    public async Task Failure_WithoutObservability_UsesTraceIdentifier()
    {
        var (_, body) = await ExecuteAsync(Error.NotFound("User", 7).ToProblem(), correlationId: null, traceId: "trace-1");

        body.GetProperty("correlationId").GetString().Should().Be("trace-1");
    }

    [Fact]
    public async Task Failure_WithMultipleErrors_ListsAllAndUsesPrimary()
    {
        var first = Error.Validation("Name", "Name is required.");
        var second = Error.Validation("Email", "Email is invalid.");

        var (_, body) = await ExecuteAsync(ResultHttpExtensions.Problem(Error.None, [first, second]));

        body.GetProperty("code").GetString().Should().Be("Validation.Name");
        body.GetProperty("errors").GetArrayLength().Should().Be(2);
    }

    [Fact]
    public async Task Failure_WithoutUsableError_Is500Unexpected()
    {
        var (response, body) = await ExecuteAsync(ResultHttpExtensions.Problem(Error.None, null));

        response.StatusCode.Should().Be(500);
        body.GetProperty("code").GetString().Should().Be(ProblemResponse.UnexpectedErrorCode);
    }

    [Fact]
    public async Task ErrorDetails_AreRenderedAsDetails()
    {
        var error = new Error("Upload.TooLarge", "Too large.", ErrorType.Validation)
            .WithDetails(new Dictionary<string, object?> { ["maxSizeBytes"] = 1024 });

        var (_, body) = await ExecuteAsync(error.ToProblem());

        body.GetProperty("details").GetProperty("maxSizeBytes").GetInt32().Should().Be(1024);
    }

    [Fact]
#pragma warning disable CS0618 // the 2.0.0 forwarder must keep working
    public async Task ObsoleteAspNetCoreErrorDetails_ForwardsToCore()
    {
        var error = StangaNetLib.AspNetCore.Errors.ErrorDetails.WithDetails(
            Error.Validation("X", "Y"), new Dictionary<string, object?> { ["n"] = 1 });

        error.TryGetDetails(out var details).Should().BeTrue();
        details!["n"].Should().Be(1);
        var (_, body) = await ExecuteAsync(error.ToProblem());
        body.GetProperty("details").GetProperty("n").GetInt32().Should().Be(1);
    }
#pragma warning restore CS0618

    [Theory]
    [InlineData(413, "Payload Too Large", "https://tools.ietf.org/html/rfc9110#section-15.5.14")]
    [InlineData(429, "Too Many Requests", "https://tools.ietf.org/html/rfc6585#section-4")]
    [InlineData(503, "Service Unavailable", "https://tools.ietf.org/html/rfc9110#section-15.6.4")]
    [InlineData(418, "I'm a teapot", "about:blank")]
    public async Task WriteAsync_WithExplicitStatus_UsesItForStatusTitleAndType(int status, string title, string type)
    {
        var context = NewContext();
        var error = new Error("Upload.TooLarge", "Too large.", ErrorType.Validation);

        await ProblemResponse.WriteAsync(context, status, error);

        context.Response.StatusCode.Should().Be(status);
        var body = await ReadBodyAsync(context);
        body.GetProperty("status").GetInt32().Should().Be(status);
        body.GetProperty("title").GetString().Should().Be(title);
        body.GetProperty("type").GetString().Should().Be(type);
        body.GetProperty("code").GetString().Should().Be("Upload.TooLarge");
    }

    [Theory]
    [InlineData(200)]
    [InlineData(399)]
    [InlineData(600)]
    public void Create_WithStatusOutsideErrorRange_Throws(int status)
    {
        var act = () => ProblemResponse.Create(NewContext(), status, Error.Validation("X", "Y"));

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task Success_NonGeneric_Is204()
    {
        var (response, _) = await ExecuteAsync(Result.Success().ToHttpResult(), readBody: false);

        response.StatusCode.Should().Be(204);
    }

    [Fact]
    public async Task Success_Generic_Is200WithValue_OrCustomMapping()
    {
        var (ok, body) = await ExecuteAsync(Result<Dto>.Success(new Dto("a")).ToHttpResult());
        var (accepted, _) = await ExecuteAsync(Result<Dto>.Success(new Dto("a")).ToHttpResult(_ => Results.Accepted()), readBody: false);

        ok.StatusCode.Should().Be(200);
        body.GetProperty("name").GetString().Should().Be("a");
        accepted.StatusCode.Should().Be(202);
    }

    [Fact]
    public async Task Created_SetsLocationAndBody()
    {
        var id = Guid.NewGuid();

        var (response, body) = await ExecuteAsync(
            Result<Guid>.Success(id).ToCreatedResult(v => $"/api/items/{v}", v => new { id = v }));

        response.StatusCode.Should().Be(201);
        response.Headers.Location.ToString().Should().Be($"/api/items/{id}");
        body.GetProperty("id").GetGuid().Should().Be(id);
    }

    [Fact]
    public void ProblemHttpResult_ExposesStatusAndContentType()
    {
        var result = Error.Conflict("Doc.Stale", "Stale version.").ToProblem();

        result.StatusCode.Should().Be(409);
        ((IStatusCodeHttpResult)result).StatusCode.Should().Be(409);
        result.ContentType.Should().Be("application/problem+json");
    }

    [Fact]
    public void ProducesProblems_AddsProblemMetadata_DefaultAndExplicit()
    {
        var builder = WebApplication.CreateSlimBuilder();
        var app = builder.Build();
        app.MapGet("/a", () => "a").ProducesProblems();
        app.MapGet("/b", () => "b").ProducesProblems(404, 404, 409);

        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(d => d.Endpoints).ToList();
        StatusCodesOf(endpoints, "/a").Should().BeEquivalentTo(EndpointProblemMetadataExtensions.DefaultStatusCodes);
        StatusCodesOf(endpoints, "/b").Should().BeEquivalentTo([404, 409]);
    }

    // Minimal APIs add their own 200 metadata for the success response; only problem metadata is checked.
    private static IEnumerable<int> StatusCodesOf(IEnumerable<Endpoint> endpoints, string route)
        => endpoints.OfType<RouteEndpoint>().Single(e => e.RoutePattern.RawText == route)
            .Metadata.OfType<IProducesResponseTypeMetadata>()
            .Where(m => m.ContentTypes.Contains("application/problem+json"))
            .Select(m => m.StatusCode);

    private static async Task<(HttpResponse Response, JsonElement Body)> ExecuteAsync(
        IResult result, string? correlationId = "cid", string traceId = "trace", bool readBody = true)
    {
        var context = NewContext(correlationId, traceId);

        await result.ExecuteAsync(context);

        return (context.Response, readBody ? await ReadBodyAsync(context) : default);
    }

    private static DefaultHttpContext NewContext(string? correlationId = "cid", string traceId = "trace")
    {
        var services = new ServiceCollection().AddLogging();
        if (correlationId is not null)
            services.AddSingleton<ICorrelationIdAccessor>(new FixedCorrelation(correlationId));
        var context = new DefaultHttpContext
        {
            RequestServices = services.BuildServiceProvider(),
            TraceIdentifier = traceId,
        };
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<JsonElement> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(context.Response.Body);
        return document.RootElement.Clone();
    }

    private sealed record Dto(string Name);

    private sealed class FixedCorrelation(string id) : ICorrelationIdAccessor
    {
        public string? CorrelationId => id;
    }
}
