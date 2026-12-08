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
- [ ] Run Azure validation
- [x] Run Azure validation; all applicable local build, test and publish checks passed
- [ ] Commit the current project changes after approval
- [ ] Push to `main` after approval
- [ ] Monitor GitHub Actions deployment

### Phase 3: Validation
- [ ] `dotnet test --solution Placify.slnx -c Release`
- [ ] Publish web and API to the workflow's expected artifact directories
- [ ] `git diff --check`
- [ ] Confirm GitHub Actions workflow deploys the published artifacts
- [ ] Verify production website and image API respond successfully

## 8. Validation Proof

| Check | Command Run | Result | Timestamp |
|-------|-------------|--------|-----------|
| Release build | `dotnet build Placify.slnx -c Release` | Pass; 0 warnings, 0 errors | 2026-12-08 14:55 CET |
| Unit tests | `dotnet test --solution Placify.slnx -c Release` | Pass; 47 passed, 0 failed | 2026-12-08 14:55 CET |
| Web publish | `dotnet publish src/Placify.Web -c Release -o out/web` | Pass | 2026-12-08 14:55 CET |
| API publish | `dotnet publish src/Placify.Api -c Release -o out/api` | Pass | 2026-12-08 14:55 CET |
| Whitespace check | `git diff --check` | Pass; line-ending warnings only | 2026-12-08 14:55 CET |
| Static RBAC review | Checked repository for Bicep/Terraform files | N/A; no infrastructure templates | 2026-12-08 14:55 CET |

Validation executed locally. The GitHub Actions deployment and production endpoint checks remain pending until the approved push.

## 9. Files to Generate

No infrastructure files are required. The repository's existing workflow is the deployment mechanism.

## 10. Next Steps

Await explicit approval before committing or pushing the current working tree to `main`. A push to `main` starts the production deployment workflow.
