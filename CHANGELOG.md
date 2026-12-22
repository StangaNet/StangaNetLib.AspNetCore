# Changelog

All notable changes to **StangaNetLib.AspNetCore** are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]


## [2.1.0] - 2026-12-22

### Added
- `ProblemResponse.Create` / `WriteAsync` overloads with an explicit status code (400–599) for responses whose status does not follow from `ErrorType`, such as 413, 429 and 503.
- RFC type links for 405, 413, 415, 422, 429, 502, 503 and 504; `about:blank` for other 4xx codes.

### Changed
- Requires StangaNetLib.Core 2.1.0. The problem body reads `details` from `StangaNetLib.Core.Common.ErrorDetails`.

### Deprecated
- `StangaNetLib.AspNetCore.Errors.ErrorDetails`: use `StangaNetLib.Core.Common.ErrorDetails`, usable without ASP.NET Core. It forwards to Core and will be removed in 3.0.0.

## [2.0.0] - 2026-12-22

### Added
- Initial release, numbered 2.0.0 to match the StangaNetLib 2.x family (`net10.0`, `net11.0`).
- `ResultHttpExtensions`: `ToHttpResult` for `Result` (204) and `Result<T>` (200 or custom), `ToCreatedResult` (201), `Error.ToProblem()` and `Problem(error, errors)`.
- RFC 9457 problem body (`application/problem+json`) with `code`, `correlationId` (from StangaNetLib.Observability, falling back to `TraceIdentifier`), `errors[]` and optional `details`; `ProblemResponse.WriteAsync` for middleware.
- `ErrorStatusCodes.For(ErrorType)`, `ErrorDetails.WithDetails`, and `ProducesProblems()` endpoint metadata for OpenAPI.

[Unreleased]: https://github.com/StangaNet/StangaNetLib.AspNetCore/compare/v2.1.0...HEAD
[2.1.0]: https://github.com/StangaNet/StangaNetLib.AspNetCore/compare/v2.0.0...v2.1.0
[2.0.0]: https://github.com/StangaNet/StangaNetLib.AspNetCore/releases/tag/v2.0.0
