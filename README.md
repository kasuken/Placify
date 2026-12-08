<div align="center">

<img src="https://www.placify.xyz/api/draw/1200x400.svg?bg=09090b&fg=d4ff3f&text=Placify" alt="Placify" width="600">

### Placeholder images for humans, designers and AI agents

One URL → an SVG, PNG, WebP or JPEG placeholder. Any size, any color, any label.
No API key, no sign-up, CORS enabled, cached forever.

[![CI/CD](https://github.com/kasuken/Placify/actions/workflows/ci-cd.yml/badge.svg)](https://github.com/kasuken/Placify/actions/workflows/ci-cd.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![Azure Static Web Apps](https://img.shields.io/badge/Azure-Static%20Web%20Apps-0078D4?logo=microsoftazure)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![llms.txt](https://img.shields.io/badge/AI-llms.txt-d4ff3f)](https://www.placify.xyz/llms.txt)

**[placify.xyz](https://www.placify.xyz)** · [Playground](https://www.placify.xyz/#playground) · [API reference](#api-reference) · [For AI agents](#built-for-the-ai-era)

</div>

---

```html
<img src="https://www.placify.xyz/api/draw/600x400" width="600" height="400" alt="Product photo">
```

| `600x400` | `256.svg?bg=indigo&text=JD` | `400x300.webp?bg=amber&text=Product\nphoto` |
|---|---|---|
| ![](https://www.placify.xyz/api/draw/300x200) | ![](https://www.placify.xyz/api/draw/200.svg?bg=indigo&text=JD) | ![](https://www.placify.xyz/api/draw/300x200.webp?bg=amber&text=Product%5Cnphoto) |

## Why Placify

- **Zero friction** — it's just a URL. Works in HTML, Markdown, CSS, JSX, Figma, Storybook, emails and tests.
- **Four formats** — `svg` for crisp mockups, `webp`/`png`/`jpg` when you need pixels, plus `scale=2|3` for retina screens.
- **Smart defaults** — the label is the size, text color auto-contrasts with any background, Tailwind-style color names.
- **Deterministic** — the same URL always returns the same bytes, so it's safe for visual regression tests and snapshots.
- **Fast everywhere** — immutable cache headers, ETags and an in-memory render cache. Renders once, served from the edge.
- **AI-ready** — ships an [`llms.txt`](https://www.placify.xyz/llms.txt) and a copy-paste prompt so assistants stop hallucinating broken image URLs.

## API reference

```
GET https://www.placify.xyz/api/draw/{width}x{height}[.png|.svg|.webp|.jpg]
```

| Path form | Example | Notes |
|---|---|---|
| `{w}x{h}` | `/api/draw/1200x630` | Recommended. `x`, `X` or `*` as separator. |
| `{size}` | `/api/draw/256.svg` | Square image. |
| `{w}/{h}` | `/api/draw/1920/768` | Legacy form, still supported. |

| Query | Default | Description |
|---|---|---|
| `text` | `{w}×{h}` | Label, URL-encoded. A literal `\n` (`%5Cn`) starts a new line. `?text=` renders no label. Max 120 chars. |
| `bg` | `e4e4e7` | Background. Hex (3, 4, 6 or 8 digits, no `#`) or a name: `transparent black white gray slate zinc red orange amber yellow lime green emerald teal cyan sky blue indigo violet purple fuchsia pink rose`. |
| `fg` / `color` | auto | Text color, same syntax. Auto-contrasts with `bg` when omitted. |
| `format` | `png` | `png`, `svg`, `webp` or `jpg`. A file extension in the path wins. |
| `scale` | `1` | `1`–`3` (or `2x`). Multiplies the pixel size of raster images. Ignored for SVG. |

**Limits:** width and height from 1 to 4000, at most 16 million pixels after scaling.
Invalid requests return `400` with an [`application/problem+json`](https://www.rfc-editor.org/rfc/rfc9457) body that explains what to fix.

**Caching:** responses are immutable (`Cache-Control: public, max-age=31536000, immutable`) and carry a strong `ETag`.

## Built for the AI era

LLMs love to invent image URLs that 404. Placify gives them one that always works.

- **[`/llms.txt`](https://www.placify.xyz/llms.txt)** — a compact, machine-readable description of the API following the [llms.txt](https://llmstxt.org) convention. Point your agent, RAG pipeline or docs crawler at it.
- **Copy-paste prompt** — the website has a one-click prompt you can drop into ChatGPT, Copilot, Claude, v0, Lovable or your system prompt:

  > When you need a placeholder image, use Placify. Never invent image URLs.
  > URL: `https://www.placify.xyz/api/draw/{width}x{height}[.png|.svg|.webp|.jpg]` with optional `text`, `bg`, `fg` and `scale` query parameters…

- **Error messages written for machines** — every 400 response tells the caller exactly how to fix the URL, so agents can self-correct.

## Architecture

```mermaid
flowchart LR
    U[Browser · Markdown · AI agent] -->|GET /| SWA[Azure Static Web Apps]
    U -->|GET /api/draw/...| SWA
    SWA --> WEB[Blazor WebAssembly<br/>landing page + playground]
    SWA --> API[Azure Functions<br/>.NET 10 isolated worker]
    API --> P[Request parser<br/>validation + problem details]
    P --> R[SkiaSharp renderer<br/>PNG · WebP · JPEG]
    P --> S[SVG writer]
    API -.-> C[(IMemoryCache<br/>+ ETag / immutable)]
```

| Path | What lives there |
|---|---|
| `src/Placify.Api` | Azure Functions (isolated worker). `Placeholders/` holds the parser, options and SkiaSharp renderer. Bundles JetBrains Mono (OFL) so rendering is identical on every OS. |
| `src/Placify.Web` | Blazor WebAssembly site: hero, live playground, snippets (HTML, Markdown, CSS, JSX), AI prompt. `wwwroot/llms.txt` and `staticwebapp.config.json` live here. |
| `tests/Placify.Api.Tests` | xUnit v3 tests for the parser, renderer and the web ↔ API URL contract. |
| `tests/e2e` | Playwright end-to-end tests. |

## Run it locally

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download), [Azure Functions Core Tools v4](https://learn.microsoft.com/azure/azure-functions/functions-run-local) and Node.js 20+.

```bash
git clone https://github.com/kasuken/Placify.git && cd Placify
npm install
cp src/Placify.Api/local.settings.example.json src/Placify.Api/local.settings.json
npm start
```

`npm start` uses the [Static Web Apps CLI](https://azure.github.io/static-web-apps-cli/) (`swa-cli.config.json`) to run the Blazor dev server on :5000 and the Functions host on :7071 behind one origin. Open <http://localhost:4280>. The first run builds both projects, so it can take a minute.

### Tests

```bash
dotnet test --solution Placify.slnx       # unit + contract tests
npx playwright install chromium           # first time only
npm run test:e2e                          # e2e against http://localhost:4280 (override with BASE_URL)
```

## Deploy

Every push to `main` runs [`.github/workflows/ci-cd.yml`](.github/workflows/ci-cd.yml): it tests, publishes both projects and deploys them to Azure Static Web Apps. Pull requests get their own preview environment. The API runs on the `dotnet-isolated:10.0` runtime configured in `staticwebapp.config.json`.

To deploy your own copy, create a Static Web App, add its deployment token as the `AZURE_STATIC_WEB_APPS_API_TOKEN_DELIGHTFUL_CLIFF_0E6AE8103` secret (or rename it in the workflow) and push.

## What's new in v2

Placify was rebuilt from the ground up:

- .NET 6 in-process Functions → **.NET 10 isolated worker**
- `System.Drawing` (Windows only) → **SkiaSharp** with a bundled font, plus **SVG, WebP and JPEG** output
- Redis cache → **immutable HTTP caching, ETags and an in-memory cache** (no extra infrastructure)
- Bootstrap template → a **new design system** and live playground
- New: named colors, auto-contrast text, multi-line labels, retina `scale`, problem-details errors, `llms.txt`, unit and e2e tests

All the old URLs (`/api/draw/1920/768?bg=…&fg=…&text=…`) keep working.

## Contributing

Issues and pull requests are welcome. Run `dotnet test` before opening a PR — the build treats warnings as errors. AI coding agents should read [`AGENTS.md`](AGENTS.md) first.

## License

Placify is licensed under the [MIT License](LICENSE).

Placify started as a live-coded project — watch the [original timelapse](https://user-images.githubusercontent.com/2757486/186433873-9fceede9-54ed-4552-a300-75ef4226142b.mp4).

---

<div align="center">Made by <a href="https://github.com/kasuken">Emanuele Bartolesi</a></div>
