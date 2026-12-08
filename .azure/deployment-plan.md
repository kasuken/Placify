# Azure Deployment Plan

> **Status:** Validated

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
- [ ] Commit and push the optimized API publish workflow
- [ ] Monitor the retry and verify production endpoints

### Phase 3: Validation
- [x] `dotnet test --solution Placify.slnx -c Release`
- [x] `dotnet publish src/Placify.Web -c Release -o out/web`
- [x] `dotnet publish src/Placify.Api -c Release -r win-x64 --self-contained false -p:DebugType=None -p:DebugSymbols=false -o out/api`
- [x] Confirm the compressed API package stays below 100 MiB
- [x] `dotnet build Placify.slnx -c Release`
- [x] `git diff --check`
- [ ] Confirm GitHub Actions workflow deploys the published artifacts
- [ ] Verify production website and image API respond successfully

## 8. Validation Proof

| Check | Command Run | Result | Timestamp |
|-------|-------------|--------|-----------|
| Unit tests | `dotnet test --solution Placify.slnx -c Release` | Pass; 47 passed, 0 failed | 2026-12-08 15:09 CET |
| Web publish | `dotnet publish src/Placify.Web -c Release -o out/web` | Pass | 2026-12-08 15:09 CET |
| API publish | `dotnet publish src/Placify.Api -c Release -r win-x64 --self-contained false -p:DebugType=None -p:DebugSymbols=false -o out/api` | Pass; Windows x64 artifact, 32.61 MiB zipped | 2026-12-08 15:09 CET |
| Release build | `dotnet build Placify.slnx -c Release` | Pass; 0 warnings, 0 errors | 2026-12-08 15:09 CET |
| Whitespace check | `git diff --check` | Pass | 2026-12-08 15:09 CET |
| Static RBAC review | Checked repository for Bicep/Terraform files | N/A; no infrastructure templates | 2026-12-08 14:55 CET |

The initial workflow deployment failed because the unfiltered API publish exceeded the 100 MiB Static Web Apps limit. Windows x64 publishing with native debug symbols excluded produces a 32.61 MiB archive. GitHub Actions deployment and production endpoint checks remain pending.

## 9. Files to Generate

No infrastructure files are required. The repository's existing workflow is the deployment mechanism.

## 10. Next Steps

The deployment workflow is validated locally with a 32.61 MiB Windows x64 API archive. Push the optimized workflow to `main`, monitor the GitHub Actions run, then verify the production website and API.
