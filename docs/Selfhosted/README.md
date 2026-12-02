# Self-hosted

Operational runbooks for running Lumini on self-hosted infrastructure.

Unlike `docs/Architecture/` (ADR-style *decisions*), this folder holds the
concrete *how-to* steps for the self-hosted environment.

- [`01-K3s-Deployment.md`](01-K3s-Deployment.md) — deploying services to the
  self-hosted **k3s** cluster from the Azure DevOps pipelines (node bootstrap,
  private-registry pull, the `lumini-service` Helm chart, in-cluster PostgreSQL,
  and the pipeline deploy step). Counterpart to
  [`../Architecture/07-CICD-Pipelines.md`](../Architecture/07-CICD-Pipelines.md).
