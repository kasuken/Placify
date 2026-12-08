# AGENTS.md

Guidance for AI coding agents working on Placify.

## Project

Placify is a placeholder image service: `GET /api/draw/{w}x{h}[.ext]?text&bg&fg&scale` returns an image. It is an Azure Static Web App with:

- `src/Placify.Api`: Azure Functions, .NET 10 isolated worker. `DrawFunction.cs` is the only HTTP endpoint. `Placeholders/PlaceholderRequestParser.cs` defines the public URL grammar and validation, and `Placeholders/PlaceholderRenderer.cs` renders with SkiaSharp (raster) or writes SVG by hand.
- `src/Placify.Web`: Blazor WebAssembly landing page and playground. `PlaceholderUrl.cs` builds URLs and snippets on the client.
- `tests/Placify.Api.Tests`: xUnit v3 tests on Microsoft.Testing.Platform. `tests/e2e`: Playwright.

## Commands

```bash
dotnet build Placify.slnx
dotnet test --solution Placify.slnx
npm run test:e2e        # needs the local stack on :4280 (see README)
```

## Rules

- **The URL grammar is a public contract.** Never break existing URLs, including the legacy `/{w}/{h}` form. When you change the grammar, update the parser tests, `PlaceholderUrlTests` (the web ↔ API round-trip), `src/Placify.Web/wwwroot/llms.txt`, `AiPrompt.cs` and the README API reference together.
- Rendering must stay deterministic: the same URL must always return the same bytes. If the output changes, bump the `v2|` prefix in `PlaceholderOptions.CacheKey`.
- Always XML-escape user text in SVG output.
- Warnings are errors (`Directory.Build.props`). Make members `static` when they don't use instance state (CA1822).
- Keep `Microsoft.ApplicationInsights.WorkerService` on 2.x, because 3.x breaks `ConfigureFunctionsApplicationInsights`.
- UI: dark-first, minimalist, sharp contrast, a single lime accent (`#d4ff3f`), system fonts only, and respect `prefers-reduced-motion`. All styles live in `wwwroot/css/app.css`.
