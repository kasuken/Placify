# Azure Deployment Plan

> **Status:** Deployed

Generated: 2026-12-08

## 1. Project Overview

**Goal:** Publish the Placify revamp to the existing production Azure Static Web App.

**Path:** Modernize existing application

## 2. Requirements

| Attribute | Value |
|-----------|-------|
| Classification | Production |
| Scale | Existing production workload |
| Budget | No infrastructure changes |
| Subscription | Not selected here; existing Static Web Apps deployment token selects the target |
| Location | Unchanged; no Azure resources will be provisioned |

## 3. Components Detected

| Component | Type | Technology | Path |
|-----------|------|------------|------|
| Placify website | Frontend | Blazor WebAssembly, .NET 10 | `src/Placify.Web` |
| Image API | API | Azure Functions isolated worker, .NET 10 | `src/Placify.Api` |
| Deployment | CI/CD | GitHub Actions and Azure Static Web Apps deploy action | `.github/workflows/ci-cd.yml` |

## 4. Recipe Selection

**Selected:** Existing GitHub Actions deployment workflow

**Rationale:** The repository already has a configured Azure Static Web Apps deployment token. The local workflow builds and tests both applications, publishes them, then deploys the artifacts. No AZD project or infrastructure provisioning is needed.

## 5. Architecture

**Stack:** Existing Azure Static Web Apps hosting, with an Azure Functions API.

### Service Mapping

| Component | Azure Service | SKU |
|-----------|---------------|-----|
| Website and API | Existing Azure Static Web Apps resource | Unchanged |

### Supporting Services

No new supporting services will be created or modified.

## 6. Provisioning Limit Checklist

No Azure resources will be provisioned or resized. The deployment uploads application artifacts to the existing Static Web Apps resource; quota checks are not applicable.

| Resource Type | Number to Deploy | Total After Deployment | Limit/Quota | Notes |
|---------------|------------------|------------------------|-------------|-------|
| New Azure resources | 0 | 0 | N/A | Existing resource only; no provisioning |

**Status:** No quota change.

## 7. Execution Checklist

### Phase 1: Planning
- [x] Analyze workspace and existing deployment workflow
- [x] Identify the existing Static Web Apps target
- [x] Confirm no Azure resources will be provisioned
- [x] User approval to commit and push the current changes to `main`

### Phase 2: Execution
- [x] Run Azure validation
- [x] Commit and push the initial revamp to `main` (commit `8338089`)
- [x] Monitor initial GitHub Actions run; deployment failed on the 100 MiB API package limit
- [x] Commit and push the optimized API publish workflow (commit `740c225`)
- [x] Monitor retry; Oryx attempted to rebuild the pre-published API artifact
- [x] Restore the API build-skip setting and push the corrected workflow (commit `f32e736`)
- [x] Monitor deployment; GitHub Actions completed successfully

### Phase 3: Validation
- [x] `dotnet test --solution Placify.slnx -c Release`
- [x] `dotnet publish src/Placify.Web -c Release -o out/web`
- [x] `dotnet publish src/Placify.Api -c Release -r win-x64 --self-contained false -p:DebugType=None -p:DebugSymbols=false -o out/api`
- [x] Confirm the compressed API package stays below 100 MiB
- [x] `dotnet build Placify.slnx -c Release`
- [x] `git diff --check`
- [x] Confirm GitHub Actions workflow deploys the published artifacts
- [x] Verify production website and image API respond successfully

## 8. Validation Proof

| Check | Command Run | Result | Timestamp |
|-------|-------------|--------|-----------|
| Unit tests | `dotnet test --solution Placify.slnx -c Release` | Pass; 47 passed, 0 failed | 2026-12-08 15:15 CET |
| Web publish | `dotnet publish src/Placify.Web -c Release -o out/web` | Pass | 2026-12-08 15:15 CET |
| API publish | `dotnet publish src/Placify.Api -c Release -r win-x64 --self-contained false -p:DebugType=None -p:DebugSymbols=false -o out/api` | Pass; Windows x64 artifact, 32.61 MiB zipped | 2026-12-08 15:15 CET |
| Release build | `dotnet build Placify.slnx -c Release` | Pass; 0 warnings, 0 errors | 2026-12-08 15:15 CET |
| Whitespace check | `git diff --check` | Pass | 2026-12-08 15:15 CET |
| Static RBAC review | Checked repository for Bicep/Terraform files | N/A; no infrastructure templates | 2026-12-08 15:15 CET |
| GitHub Actions deploy | `gh run view 48080144093 --repo kasuken/Placify` | Success; deployed commit `f32e7363cfaf78e6238607f898386e37ede5fe91` | 2026-12-08 15:24 CET |
| Production site | `curl https://www.placify.xyz/` | HTTP 200 | 2026-12-08 15:24 CET |
| AI documentation | `curl https://www.placify.xyz/llms.txt` | HTTP 200 | 2026-12-08 15:24 CET |
| Image API | `curl https://www.placify.xyz/api/draw/128x96.svg?bg=indigo&text=deployed` | HTTP 200; `image/svg+xml` | 2026-12-08 15:24 CET |
| API validation error | `curl https://www.placify.xyz/api/draw/0x0` | HTTP 400; `application/problem+json` | 2026-12-08 15:24 CET |

The first workflow attempt failed because the unfiltered API publish exceeded the 100 MiB Static Web Apps limit. The second attempted Oryx to rebuild the pre-published API artifact. The corrected configuration retains `skip_api_build` (the deploy action honored it in the first attempt) and publishes a 32.61 MiB Windows x64 archive with native debug symbols excluded. The corrected production deployment and endpoint checks succeeded.

## 9. Files to Generate

No infrastructure files are required. The repository's existing workflow is the deployment mechanism.

## 10. Next Steps

Deployment is complete. Future pushes to `main` run the validated GitHub Actions deployment workflow.
