# StangaNetLib.AspNetCore

[![.NET CI](https://github.com/StangaNet/StangaNetLib.AspNetCore/actions/workflows/main.yml/badge.svg)](https://github.com/StangaNet/StangaNetLib.AspNetCore/actions/workflows/main.yml)
![NuGet](https://img.shields.io/badge/nuget-2.1.0-blue)
![.NET](https://img.shields.io/badge/.NET-10.0%20%7C%2011.0-512BD4)

ASP.NET Core integration for [`StangaNetLib.Core`](https://github.com/StangaNet/StangaNetLib.Core) results: turns `Result`, `Result<T>` and `Error` into HTTP responses, with failures written as **RFC 9457 problem details** that carry a stable error `code` and the request's correlation id from [`StangaNetLib.Observability`](https://github.com/StangaNet/StangaNetLib.Observability).

## Installation

Hosted on **GitHub Packages**:

```xml
<PackageReference Include="StangaNetLib.AspNetCore" Version="2.1.0" />
```

## Supported frameworks

| Package version | Target frameworks | Status |
|---|---|---|
| 2.x | `net10.0`, `net11.0` | Active |

The first release is 2.0.0, in line with the rest of the StangaNetLib 2.x family; there is no 1.x.

See [CHANGELOG.md](./CHANGELOG.md) for release history.

## How it's built

This library is developed together with several AI models (cloud-hosted and locally-run) from its first release, and every change is reviewed by the maintainer before a release.

The 2.x line is an experimental environment: Semantic Versioning is respected, but the library is not guaranteed for critical production use. See [AI in StangaNet development](https://github.com/StangaNet/.github/blob/main/AI.md).

## Contents

| Namespace | Types | Purpose |
|---|---|---|
| `StangaNetLib.AspNetCore.Http` | `ResultHttpExtensions`, `ProblemHttpResult`, `ProblemResponse`, `ErrorStatusCodes`, `EndpointProblemMetadataExtensions` | Result → `IResult`, problem body, status mapping, OpenAPI metadata |
| `StangaNetLib.AspNetCore.Errors` | `ErrorDetails` (obsolete since 2.1.0) | Forwards to `StangaNetLib.Core.Common.ErrorDetails` |

## Quick Start

```csharp
var api = app.MapGroup("/api").ProducesProblems(); // 400, 401, 403, 404, 409, 500 in OpenAPI

api.MapGet("/documents/{id:guid}", async (Guid id, IDocumentService documents, CancellationToken ct) =>
    (await documents.GetAsync(id, ct)).ToHttpResult());                       // 200 or problem

api.MapPost("/documents", async (CreateDocument command, IDocumentService documents, CancellationToken ct) =>
    (await documents.CreateAsync(command, ct))
        .ToCreatedResult(id => $"/api/documents/{id}", id => new { id }));   // 201 or problem

api.MapDelete("/documents/{id:guid}", async (Guid id, IDocumentService documents, CancellationToken ct) =>
    (await documents.DeleteAsync(id, ct)).ToHttpResult());                    // 204 or problem
```

## Problem body

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "detail": "The file is too large.",
  "code": "Document.TooLarge",
  "correlationId": "4f2c9a1b",
  "errors": [
    { "code": "Document.TooLarge", "description": "The file is too large.", "type": "Validation" }
  ],
  "details": { "maxSizeBytes": 10485760 }
}
```

- Content type `application/problem+json`. `status`, `title`, `detail` and `correlationId` are the same members written by the Observability exception middleware, so handled and unhandled errors share one base shape.
- `code` and `detail` come from the primary error: the `Error` of the result, or the first of `Errors` when it is empty. A failure with no usable error becomes `Internal.Unexpected` (500).
- `correlationId` comes from `ICorrelationIdAccessor` when Observability is registered, otherwise from `HttpContext.TraceIdentifier`.
- `details` appears only when attached with `error.WithDetails(...)` from `StangaNetLib.Core.Common.ErrorDetails` (Core 2.1.0), which domain and application layers can call without referencing ASP.NET Core. Never put secrets or third-party personal data in it.

| `ErrorType` | Status |
|---|---|
| `Validation` | 400 |
| `Unauthorized` | 401 |
| `Forbidden` | 403 |
| `NotFound` | 404 |
| `Conflict` | 409 |
| `Internal`, `None` | 500 |

## Middleware and filters

`ProblemResponse.WriteAsync(context, error, errors)` writes the same body from middleware, for example to turn a malformed JSON request into a 400 with a stable code:

```csharp
catch (BadHttpRequestException)
{
    await ProblemResponse.WriteAsync(context, Error.Validation("Body", "The request body is not valid JSON."));
}
```

When the status does not follow from `ErrorType` (413, 429, 503, ...), pass it explicitly; `title` and `type` follow the status:

```csharp
await ProblemResponse.WriteAsync(context, StatusCodes.Status429TooManyRequests,
    new Error("Auth.RateLimited", "Too many attempts. Try again later.", ErrorType.Validation));
```

## OpenAPI

`ProducesProblems()` adds `ProducesResponseTypeMetadata` entries with `ProblemDetails` and `application/problem+json`. Both Swashbuckle and `Microsoft.AspNetCore.OpenApi` read them, so the package does not depend on either.

## License

Apache-2.0. See [LICENSE](./LICENSE).
