# Architecture

This folder is the home for Lumini's architecture decisions and reference documentation.

These documents describe the architecture **as it is actually implemented in the codebase**. They are kept deliberately grounded: when code and a document disagree, the code wins and the document should be updated. Speculative or product-specific material does not belong here until it is decided and reflected in code.

## Contents

| Document | Scope |
|---|---|
| [01-Solution-Structure.md](01-Solution-Structure.md) | Repository layout, zones (Platform, Quant and LeadGen frontends; the backend services), project naming, solution folders; the Quant lab engine library |
| [02-Service-Architecture.md](02-Service-Architecture.md) | Per-service layering: Clean Architecture, DDD, CQRS, DI composition |
| [03-SDK-and-Contracts.md](03-SDK-and-Contracts.md) | SDK-first integration, CQRS contracts, `Result` envelope, pagination, Refit clients |
| [04-Api-Endpoints.md](04-Api-Endpoints.md) | `IEndpoint` registration, mediated endpoints, data binding, response decoration |
| [05-BFF-Topology.md](05-BFF-Topology.md) | Blazor WASM + BFF topology and YARP reverse proxy; Platform.Web; the LeadGen frontend (standalone WASM placeholder) |
| [quant/README.md](quant/README.md) | The Quant zone: its map, the shell and hosting, the lab framework, one file per lab, Quant's current state ([quant/status.md](quant/status.md)) |
| [06-Orchestration.md](06-Orchestration.md) | .NET Aspire AppHost, ServiceDefaults, service discovery |
| [07-CICD-Pipelines.md](07-CICD-Pipelines.md) | ADR: trunk-based + multi-stage CI/CD, two Terraform roots, per-env registry |
| [08-Testing-Strategy.md](08-Testing-Strategy.md) | ADR: unit testing strategy, the first in-process integration tier, numeric tests, `test/` layout, toolchain, the "every feature is tested" rule, CI merge gating |
| [09-Persistence-and-CQRS.md](09-Persistence-and-CQRS.md) | Read/write DbContext split, EF conventions, repositories, command-commit pipeline, migrations, domain-event dispatch |
| [10-Roles-and-Access.md](10-Roles-and-Access.md) | Role aggregate business rules, the hardcoded entity-type-access catalog, Read/Write access levels, the seeded Platform Admin role, and the Quant and LeadGen records |
| [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md) | The identity seam and its claims, reading the caller, user identities, effective permissions, the request gate, read scoping |

## How to use

- Start with `01` for the big picture, then `02` for how a single service is built.
- `03`/`04` describe the BuildingBlocks contracts and machinery that every service reuses.
- `05` covers the client-facing edge; `quant/` covers Quant's frontend - read its map, then only the file you need.

## Infrastructure & deployment (outside this folder)

Infra-as-code and deploy specifics live next to the code they manage, not here:

- [`../../terraform/azure-devops/README.md`](../../terraform/azure-devops/README.md) — Azure DevOps setup (pipelines, environments, registry credentials).
- [`../../terraform/azure-infra/README.md`](../../terraform/azure-infra/README.md) — the application's Azure infra (resource group, Key Vault, App Configuration) per env.
- [`../Selfhosted/01-K3s-Deployment.md`](../Selfhosted/01-K3s-Deployment.md) — deploying to the self-hosted k3s cluster (Helm chart, in-cluster Postgres, the `access-db` connection-string Secret).
- [`07-CICD-Pipelines.md`](07-CICD-Pipelines.md) — the CI/CD model that ties them together.

## Conventions for this folder

- One decision has one primary home; avoid duplicating the same rule across documents.
- Record unresolved decisions explicitly as open questions rather than burying them in prose.
- ADR-style records (one decision per file, with context/decision/consequences) are welcome here as the project grows.
