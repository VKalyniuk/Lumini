# Self-hosted k3s — deployment runbook

How Lumini services are deployed to the self-hosted **k3s** cluster from the
Azure DevOps pipelines.

**Status:** Active · **Applies to:** `pipelines/`, `deploy/`, the k3s node
**Target environment:** `dev` (single self-hosted node)

> This document is the operational counterpart to
> [`../Architecture/07-CICD-Pipelines.md`](../Architecture/07-CICD-Pipelines.md).
> The CI/CD ADR explains the *build-once / promote* model and leaves the runtime
> deploy as a placeholder; this runbook fills that placeholder for k3s.

---

## 1. Topology and decisions

| Concern | Decision (dev) |
|---|---|
| Cluster | Self-hosted **k3s**, single node |
| Deploy model | **Push** — the ADO agent runs `helm upgrade --install` directly against the local cluster |
| Agent location | The `SH-Ubuntu` self-hosted agent runs **on the same VM as k3s**, so `kubeconfig` is a local file and no VPN/tunnel is needed |
| Image registry | Existing **private Docker registry**; k3s pulls via node-level `registries.yaml` (no per-namespace `imagePullSecret`) |
| App packaging | One reusable Helm chart `deploy/charts/lumini-service`, one values file per service+env |
| Edge exposure | The three BFFs (Platform, Quant, LeadGen) are published **only through the Traefik ingress over HTTPS**, each on its own host. Their Services are `ClusterIP`: no node port serves them over plain HTTP, because Platform's browser session token is a bearer. |
| Database | **PostgreSQL in-cluster** (StatefulSet + `local-path` PVC) |
| App environment | Pods run with `ASPNETCORE_ENVIRONMENT=Dev` — a deployed environment, so no ASP.NET dev-only middleware is active (see §7) |
| Health probes | Served on a **management port** (`8081`) that no Service or Ingress publishes; probes reach it inside the pod, public traffic cannot (§7) |
| Terraform | **Not used** for k3s. Terraform stays scoped to Azure DevOps. Node setup is the one-time manual steps in §2. |

Naming used throughout: namespace `lumini-dev`, Helm release = service name
(`access`, `customer`, `notifications`, `platform`, `quant`, `leadgen`, `leadgensearch`). Image tag = the immutable `$(Build.BuildId)` already
produced by the Build stage.

### 1.1 Who applies what — manual vs automated

The ADO agent runs **on the same VM as k3s** and checks out the repo into its
working directory on every run. So `deploy/` is already present on the node
during a build — **nothing under `deploy/` is copied to the VM by hand.** The
pipeline runs `helm` straight from that checkout.

| File / folder | Purpose | Applied by | When |
|---|---|---|---|
| `deploy/charts/lumini-service/**` | Generic Helm chart — the shape of every service's Deployment/Service/Ingress | **Pipeline** (`helm upgrade --install`) | Every push to `main` |
| `deploy/values/<service>-dev.yaml` | Per-service dev parameters (ports, ingress, behaviour env — **no** connection strings/secrets) | **Pipeline** (`-f deploy/values/...`) | Every push to `main` |
| `deploy/postgres/postgres.dev.yaml` | In-cluster PostgreSQL (stateful, one-off) | **"Bootstrap DEV" pipeline** (`pipelines/bootstrap-dev.yml`), manually queued | Once, at bootstrap (§3) |
| `deploy/rabbitmq/rabbitmq.dev.yaml` | In-cluster RabbitMQ, the message bus (stateful, one-off) | **"Bootstrap DEV" pipeline**, manually queued | Once, at bootstrap (§3.4) |
| `deploy/mailpit/mailpit.dev.yaml` | Mailpit, the mail catcher Notifications sends to (stateless, no Secret) | **"Bootstrap DEV" pipeline**, manually queued | Once, at bootstrap (§3.5) |
| Cluster `Secret`s (`postgres`, `access-db`, `customer-db`, `notifications-db`, `leadgensearch-db`, `leadgensearch-places`, `bff-db`, `caller-token`, `access-admin`, `rabbitmq`, `messaging`) | Connection strings, the broker's credentials, the caller-token signing key, the seeded administrator's first password — **never in the repo**, built from the Key Vault-linked `secrets-dev` variable group | **"Bootstrap DEV" pipeline**, manually queued | At bootstrap, and again whenever a secret is added or rotated (§3.1) |
| `/etc/rancher/k3s/registries.yaml` | Node-level private-registry auth — **not in the repo**, it is a node file | **You, by hand** | Once, at bootstrap (§2.1) |
| `/etc/rancher/k3s/k3s.yaml` (kubeconfig mode) | Agent's read access to the cluster — **not in the repo** | **You, by hand** | Once, at bootstrap (§2.2) |

So you touch the node directly only for the node-level node config in §2.1–§2.2.
PostgreSQL is stood up by the **manually-queued bootstrap pipeline** (§3), and
after that every service rollout is automated: push to `main` → build → push
image → `helm upgrade --install` from the agent's checkout.

Postgres is deliberately **outside** the per-service automated rollout: it is a
stateful, one-off resource stood up once and left alone, whereas services are
re-deployed on every commit. It still has its own pipeline (idempotent
`kubectl apply`), just a separate, manually-triggered one — not the per-commit CD.

---

## 2. One-time node bootstrap

Run these **once** on the k3s VM. They are intentionally outside the repo and
outside Terraform — they are host configuration, not application state.

### 2.1 Let the cluster pull from the private registry

Configure the registry natively in k3s so every pod pulls without needing an
`imagePullSecret` in each namespace.

> **The host key must exactly match the host in `image.repository`**, including
> the port (e.g. `vkalyniukkuber.sharpminds.com:5000`). containerd matches
> registry config by host string — a mismatch (e.g. `127.0.0.1:5000` vs the real
> hostname) silently leaves the registry unconfigured, so the pull falls back to
> anonymous HTTPS and fails.

Create `/etc/rancher/k3s/registries.yaml`. Pick the block that matches how your
registry serves traffic:

**Plain HTTP registry** (containerd defaults to HTTPS, so you MUST declare an
`http://` endpoint — otherwise the pull fails with
`http: server gave HTTP response to HTTPS client`):

```yaml
mirrors:
  "vkalyniukkuber.sharpminds.com:5000":      # <-- your registry host:port
    endpoint:
      - "http://vkalyniukkuber.sharpminds.com:5000"
configs:
  "vkalyniukkuber.sharpminds.com:5000":
    auth:                                     # omit if the registry is anonymous
      username: "<registry-user>"
      password: "<registry-password>"
```

**HTTPS with a self-signed cert** — keep the default HTTPS endpoint and trust the
cert:

```yaml
configs:
  "vkalyniukkuber.sharpminds.com:5000":
    auth:
      username: "<registry-user>"
      password: "<registry-password>"
    tls:
      ca_file: /etc/ssl/certs/registry-ca.crt   # or, dev shortcut: insecure_skip_verify: true
```

Apply by restarting k3s:

```bash
sudo systemctl restart k3s
```

> `tls.insecure_skip_verify` only relaxes *certificate verification* on an HTTPS
> endpoint — it does **not** make containerd speak HTTP. A plain-HTTP registry
> needs the `mirrors` + `http://` endpoint above.

### 2.2 Give the ADO agent access to kubeconfig

k3s writes `/etc/rancher/k3s/k3s.yaml` as `root:root 0600`. The pipeline runs as
the agent service user, so grant it read access. Cleanest is to set the mode at
install time; if k3s is already installed, relax the file mode.

Reinstall/upgrade with a readable kubeconfig mode:

```bash
curl -sfL https://get.k3s.io | INSTALL_K3S_EXEC="--write-kubeconfig-mode=644" sh -
```

Or, on an existing install, set it in `/etc/rancher/k3s/config.yaml`:

```yaml
write-kubeconfig-mode: "0644"
```

then `sudo systemctl restart k3s`.

The pipeline points `KUBECONFIG` at this file (see §5). Verify as the agent user:

```bash
sudo -u <agent-user> KUBECONFIG=/etc/rancher/k3s/k3s.yaml kubectl get nodes
```

### 2.3 Install Helm on the agent/node

```bash
curl -fsSL https://raw.githubusercontent.com/helm/helm/main/scripts/get-helm-3 | bash
helm version
```

Traefik ingress ships with k3s, so nothing else to install for routing.

### 2.4 Create the namespace

```bash
kubectl create namespace lumini-dev
```

---

## 3. PostgreSQL in-cluster

A minimal single-instance Postgres for `dev`, backed by k3s's default
`local-path` storage provisioner, living in `lumini-dev`.

> This is a **dev-grade** single replica with node-local storage — fine for one
> node, not HA. Production should revisit (managed PG or an operator).

**Stateful, so it is deployed once, separately from the stateless services.**
The per-service CD pipelines roll services out on every commit via Helm; the DB
is stood up by a dedicated **bootstrap pipeline** and then left alone (see §3.2).

The workload manifest is `deploy/postgres/postgres.dev.yaml` — a headless Service
+ a StatefulSet with a `local-path` PVC. It deliberately **does not contain the
Secret**, so no password is committed; the credentials Secret (`postgres`:
`POSTGRES_USER` / `POSTGRES_PASSWORD` / `POSTGRES_DB`) is created separately from
a Key Vault-backed variable group.

### 3.1 Prerequisite — the `secrets-dev` variable group

**`secrets-dev`** is the home for app secrets — DB credentials and other
resources. It is created by Terraform (`terraform/azure-devops/environments`, the
`Azure DevOps` pipeline's Dev stage), Key Vault-linked like `docker-registry-<env>`:
the values live in `kv-lumini-dev-app` and the pipeline resolves them at queue time.
Unlike the registry group it is **not** authorized project-wide: only
"Bootstrap DEV" may use it (spec 017). Do not create it by hand — Terraform would
fail on the duplicate name. It holds these variables:

| Variable | Feeds | Notes |
|---|---|---|
| `postgres-password` | the `postgres`, `access-db`, `customer-db`, `notifications-db`, `leadgensearch-db` and `bff-db` Secrets | the `lumini` DB user's password: the one credential every service connects with. Named like the AppHost's local `postgres-password` parameter. Generated by Terraform (`random_password.postgres`) |
| `rabbitmq-password` | the `rabbitmq` and `messaging` Secrets | the broker user `lumini`'s password, and part of the `amqp://` connection string Access, Customer, Notifications and LeadGenSearch mount. Generated by Terraform (`random_password.rabbitmq`, spec 022) |
| `caller-token-signing-key` | the `caller-token` Secret | the symmetric key the BFF signs the caller token with and every service validates against. 32 bytes or more. Generated by Terraform (`random_password.caller_token_signing_key`) |
| `cache-access-password`, `cache-customer-password`, `cache-notifications-password`, `cache-quant-password`, `cache-leadgensearch-password` | the `cache-acl` Secret (as SHA-256 hashes) and the `access-cache`, `customer-cache`, `notifications-cache`, `quant-cache` Secrets | one Valkey ACL user per service (spec 030). Generated by Terraform (`random_password.cache`, alphanumeric: a comma or `=` would end the connection string) |
| `places-api-key` | the `leadgensearch-places` Secret (`Places__ApiKey`) | the Google Places API (New) key LeadGenSearch searches with, restricted to Places API (New) in Google Cloud. Supplied as `TF_VAR_places_api_key` in `lumini-terraform-azure-dev`; a sensitive Terraform variable, written to the `secrets-dev` group |
| `platform-administrator-password` | the `access-admin` Secret | the seeded administrator's first password. Must satisfy the password policy, or the seed logs and gives up. Supplied as `TF_VAR_platform_administrator_password` in `lumini-terraform-azure-dev` |

> The DB password sets the DB user's credential **and** is baked into every service
> connection string (`access-db`, `customer-db`, `bff-db` Secrets) — all built from the
> same `postgres-password`, so they always match. Services read the string
> from the mounted Secret, not from deploy values (see §4.2).

> The signing key lives in **one** Secret, mounted by the BFF and every service. A key
> applied to the BFF but not to a service would mint tokens nothing accepts, and the
> failure would read as a permission problem rather than a configuration one. The
> Secret carries no audience: each service's own is in its values overlay (§4.2).

> **Rotating a value** is a change in Terraform (`terraform apply
> -replace=random_password.postgres`, or a new
> `TF_VAR_platform_administrator_password`) followed by a "Bootstrap DEV" run
> (§3.2), which applies the Secrets, sets the role's password and restarts the
> services. A new administrator password changes nothing for an administrator
> that already has one; it matters for a new environment only. See
> `../Architecture/07-CICD-Pipelines.md`.

### 3.2 Deploy — the bootstrap pipeline (preferred)

`pipelines/bootstrap-dev.yml` (ADO pipeline **"Bootstrap DEV"**, created by
Terraform) runs on the k3s VM agent and, idempotently:

1. ensures the `lumini-dev` namespace,
2. creates/updates the `postgres` Secret (StatefulSet credentials) from the
   `secrets-dev` group,
3. creates/updates the `access-db` Secret — the full Access connection string
   (`ConnectionStrings__Access`, `Search Path=access`), composed from `postgres-password` +
   the non-secret host/db/user/schema,
4. creates/updates the `customer-db` Secret — the same for Customer
   (`ConnectionStrings__Customer`, `Search Path=customer`), and the `notifications-db`
   Secret for Notifications (`ConnectionStrings__Notifications`,
   `Search Path=notifications`, spec 023),
5. creates/updates the `bff-db` Secret — the same for the BFF
   (`ConnectionStrings__bff`, `Search Path=bff`): one database, a schema per
   service, a connection named after its owner,
6. creates/updates the shared `caller-token` Secret — `CallerToken__Issuer` and
   `CallerToken__SigningKey`, mounted by the BFF and by every service,
7. creates/updates the `access-admin` Secret —
   `PlatformAdministrator__Password`, the seeded administrator's first password,
8. `kubectl apply`s the workload and waits for rollout,
9. sets the `lumini` role's password to `postgres-password` (`ALTER ROLE` over the
   pod's local socket, the SQL on stdin). The image applies `POSTGRES_PASSWORD`
   only when it initializes an empty data directory, so without this a rotated
   value would reach the connection strings but not the database,
10. creates/updates the `rabbitmq` Secret (`RABBITMQ_DEFAULT_USER` /
    `RABBITMQ_DEFAULT_PASS`) and the `messaging` Secret
    (`ConnectionStrings__messaging=amqp://lumini:<password>@rabbitmq:5672`) from
    `rabbitmq-password`,
11. `kubectl apply`s the broker's workload (§3.4) and waits for rollout,
12. sets the broker user's password to `rabbitmq-password` (`rabbitmqctl
    change_password`; the password goes into the pod on stdin, so it is in no
    argument list on the agent) - the image, like Postgres's, applies
    it only to an empty data directory,
13. `kubectl apply`s Mailpit (§3.5) and waits for rollout,
14. restarts every deployment in the namespace and waits for it (none on a first
    bootstrap). Services read their Secrets at start, so this is what makes a
    changed value take effect.

The service charts mount these Secrets via `envFromSecrets` (§4.2).

It is **manual** (`trigger: none`) — queue it from the ADO UI when bootstrapping
the environment or after rotating a secret. Re-running is safe (every step is
idempotent; the PVC and its data are preserved), but it restarts every service
once.

> **The `customer` release and schema are the Customer service's** since spec 015.
> Until spec 014 the same names belonged to what is now Access; that data was moved
> to `access` when 014 was deployed, and the startup step that moved it is gone. A
> cluster still holding pre-014 data in `customer` is moved first with 014's
> *Cut-over in dev* runbook
> ([`../Specs/archive/platform/014-access-service-owns-authorization-data.md`](../Specs/archive/platform/014-access-service-owns-authorization-data.md))
> and an Access image from before spec 015.

### 3.3 Deploy — manual fallback

Without the pipeline, create the Secrets first, then apply the workload. Use the
same password in both (`PW` below):

```bash
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml
PW='<choose-a-strong-password>'
kubectl create namespace lumini-dev --dry-run=client -o yaml | kubectl apply -f -
kubectl -n lumini-dev create secret generic postgres \
  --from-literal=POSTGRES_USER=lumini \
  --from-literal=POSTGRES_PASSWORD="$PW" \
  --from-literal=POSTGRES_DB=lumini \
  --dry-run=client -o yaml | kubectl apply -f -
kubectl -n lumini-dev create secret generic access-db \
  --from-literal=ConnectionStrings__Access="Host=postgres;Port=5432;Database=lumini;Username=lumini;Password=${PW};Search Path=access" \
  --dry-run=client -o yaml | kubectl apply -f -
kubectl -n lumini-dev create secret generic customer-db \
  --from-literal=ConnectionStrings__Customer="Host=postgres;Port=5432;Database=lumini;Username=lumini;Password=${PW};Search Path=customer" \
  --dry-run=client -o yaml | kubectl apply -f -
kubectl -n lumini-dev create secret generic bff-db \
  --from-literal=ConnectionStrings__bff="Host=postgres;Port=5432;Database=lumini;Username=lumini;Password=${PW};Search Path=bff" \
  --dry-run=client -o yaml | kubectl apply -f -
kubectl -n lumini-dev create secret generic caller-token \
  --from-literal=CallerToken__Issuer=lumini:bff \
  --from-literal=CallerToken__SigningKey="$(openssl rand -base64 48)" \
  --dry-run=client -o yaml | kubectl apply -f -
kubectl -n lumini-dev create secret generic access-admin \
  --from-literal=PlatformAdministrator__Password='<choose-a-strong-password>' \
  --dry-run=client -o yaml | kubectl apply -f -
kubectl apply -f deploy/postgres/postgres.dev.yaml
kubectl -n lumini-dev rollout status statefulset/postgres
MQ='<choose-a-strong-password>'   # letters and digits: it goes into an amqp:// URI
kubectl -n lumini-dev create secret generic rabbitmq \
  --from-literal=RABBITMQ_DEFAULT_USER=lumini \
  --from-literal=RABBITMQ_DEFAULT_PASS="$MQ" \
  --dry-run=client -o yaml | kubectl apply -f -
kubectl -n lumini-dev create secret generic messaging \
  --from-literal=ConnectionStrings__messaging="amqp://lumini:${MQ}@rabbitmq:5672" \
  --dry-run=client -o yaml | kubectl apply -f -
kubectl apply -f deploy/rabbitmq/rabbitmq.dev.yaml
kubectl -n lumini-dev rollout status statefulset/rabbitmq
```

Services reach it at host `postgres` (same namespace) or
`postgres.lumini-dev.svc.cluster.local`, port `5432`. Each service reads its
connection string from its own mounted Secret (not from deploy values — §4.2). Per
the CLAUDE.md DB convention, one physical Postgres holds a **separate schema per
service** (Access → `Search Path=access`, Customer → `Search Path=customer`, the BFF
layer → `Search Path=bff`);
each schema is created by that service's own EF migrations at startup.

### 3.4 RabbitMQ in-cluster

The message bus (spec 022): Access publishes integration messages through an outbox
in its schema, Customer consumes them on its queue. A single-instance broker,
`deploy/rabbitmq/rabbitmq.dev.yaml` - a headless Service (`rabbitmq`, ports 5672 and
15672) and a StatefulSet of `rabbitmq:4-management` with a 2 Gi `local-path` PVC. Like
Postgres it is dev-grade, not HA, and **does not contain its Secret**: the `rabbitmq`
Secret (`RABBITMQ_DEFAULT_USER` / `RABBITMQ_DEFAULT_PASS`) and the services'
`messaging` Secret are created by "Bootstrap DEV" from `rabbitmq-password` (§3.2).

- **The services declare the topology.** On connecting, Access declares the `lumini`
  topic exchange and Customer its quorum queues `customer`, `customer.retry` and
  `customer.dead`. Nothing is configured on the broker by hand.
- **Access, Customer, Notifications and LeadGenSearch mount `messaging`,** so a fresh environment needs a
  "Bootstrap DEV" run before their first deploy can start a pod: without the Secret
  the pod cannot be created and the CD run times out. Once it exists, a broker that
  is down stops nothing - the services start, serve, and connect when it returns,
  and Access's outbox holds what it could not send.
- **The management UI** is not exposed. Reach it from the node with
  `kubectl -n lumini-dev port-forward svc/rabbitmq 15672:15672`, user `lumini`, the
  password from `rabbitmq-password`. A message whose handler kept failing waits in
  `customer.dead`; nothing alerts on it yet.

### 3.5 Mailpit in-cluster

The mail catcher the Notifications service sends to in dev (spec 023), so no email leaves the
environment: `deploy/mailpit/mailpit.dev.yaml` - a Service (`mailpit`, SMTP on 1025, the web UI
on 8025) and a Deployment of `axllent/mailpit:v1.31.3`, the tag the AppHost runs. Stateless, no
volume and no Secret: what it caught is gone when the pod restarts. Notifications reaches it
through its values (`Smtp__Host: mailpit`, `Smtp__Port: 1025`, `Smtp__Security: None`). The UI is
not exposed; reach it with `kubectl -n lumini-dev port-forward svc/mailpit 8025:8025`.

### 3.6 Valkey cache in-cluster

The shared cache (spec 030): `deploy/cache/cache.dev.yaml` - a ClusterIP Service `cache` on 6379
and a Deployment of one replica of `valkey/valkey:9.0.7`, the tag the AppHost runs, with no
volume, no persistence (`--save "" --appendonly no`), `--maxmemory 128mb --maxmemory-policy
allkeys-lru`, a 192Mi memory limit and TCP probes. Nothing it holds must survive a restart:
every entry is rebuilt on a miss, and throttle counters lost on a restart are accepted.

Bootstrap DEV renders the ACL file into the Secret `cache-acl`, mounted at `/etc/valkey`, with
`user default off` and one user per service, each holding a SHA-256 hash, never a password:

| User | May |
|---|---|
| `access` | `GET`, `SET`, `SETEX`, `PSETEX`, `DEL`, `UNLINK` on every key (the client removes a key with `UNLINK`) |
| `customer`, `notifications`, `leadgensearch` | `GET` on `authz-*` |
| `quant` | `GET` on `app-context:a2000000-0000-0000-0000-000000000002` |

Every user also has `+@connection +info`. It then applies the manifest, waits for the rollout,
and creates `access-cache`, `customer-cache`, `notifications-cache`, `leadgensearch-cache` and `quant-cache`, each with
`ConnectionStrings__cache=cache:6379,user=<name>,password=<pw>,abortConnect=false`; a service
mounts its own through `envFromSecrets`. The server reads the ACL file at start only, so the
pipeline's final restart applies a changed file.

**Recovery.** A stale entry: `DEL <key>` as `access`, or empty the cache with
`kubectl -n lumini-dev rollout restart deployment/cache`. **Check the ACL** after a change:
`kubectl -n lumini-dev exec deploy/cache -- valkey-cli --user access --pass <pw> ACL LOG`
lists every refused command.

**LeadGenSearch's first rollout** (spec LG-005), in this order: `terraform apply` (with `TF_VAR_places_api_key`), deploy Access, run Bootstrap DEV, deploy LeadGenSearch, then restart the cache as above so cached contexts gain the `Search` grant. The pod starting shows the `America/Los_Angeles` zone data is in the image.

---

## 4. The Helm chart

One generic chart deployed once per service, parameterised by a per-service,
per-env values file. New service = new values file, no new templates.

```
deploy/
  charts/
    lumini-service/
      Chart.yaml
      values.yaml            # defaults
      templates/
        deployment.yaml
        service.yaml
        ingress.yaml
        _helpers.tpl
  values/
    access-dev.yaml          # per service + env
    customer-dev.yaml
    notifications-dev.yaml
    platform-dev.yaml
    quant-dev.yaml
    leadgen-dev.yaml
    leadgensearch-dev.yaml
  postgres/
    postgres.dev.yaml        # §3
  rabbitmq/
    rabbitmq.dev.yaml        # §3.4
  mailpit/
    mailpit.dev.yaml         # §3.5
```

### 4.1 Chart files

`deploy/charts/lumini-service/Chart.yaml`:

```yaml
apiVersion: v2
name: lumini-service
description: Generic chart for a Lumini backend service
type: application
version: 0.1.0
appVersion: "1.0.0"
```

`deploy/charts/lumini-service/values.yaml` (defaults; overridden per service):

```yaml
nameOverride: ""              # release name is used if empty

image:
  repository: ""              # set by pipeline: <registry>/lumini/<service>
  tag: ""                     # set by pipeline: $(Build.BuildId)
  pullPolicy: IfNotPresent

replicaCount: 1

containerPort: 8080           # ASP.NET Core default in-container HTTP port (app traffic)

managementPort: 8081          # second in-container port carrying /health & /alive only.
                              # Deliberately NOT published by the Service or the ingress:
                              # kubelet probes reach it inside the pod, public traffic
                              # cannot. Set to "" to fold health onto containerPort.

service:
  type: ClusterIP             # ClusterIP | NodePort | LoadBalancer
  port: 80                    # Service port. For LoadBalancer, k3s ServiceLB binds
                              # THIS port on the node (e.g. set 8080 to expose :8080).
                              # Always targets containerPort — never managementPort.
  # nodePort: 30080           # only honoured when type: NodePort

env: {}                       # extra env vars as key: value
envFromSecrets: []            # optional Secret names to envFrom, in order. A later
                              # Secret wins on a duplicate key. Secrets are created by
                              # the Bootstrap pipeline, never by this chart.

resources:
  requests:
    cpu: 50m
    memory: 128Mi
  limits:
    cpu: 500m
    memory: 512Mi

ingress:
  enabled: true
  className: traefik
  host: ""                    # e.g. platform.dev.lumini.local
  path: /

probes:
  enabled: true
  livenessPath: /alive
  readinessPath: /health
```

`deploy/charts/lumini-service/templates/_helpers.tpl`:

```yaml
{{- define "lumini-service.name" -}}
{{- default .Release.Name .Values.nameOverride -}}
{{- end -}}

{{- define "lumini-service.labels" -}}
app.kubernetes.io/name: {{ include "lumini-service.name" . }}
app.kubernetes.io/instance: {{ .Release.Name }}
app.kubernetes.io/managed-by: {{ .Release.Service }}
{{- end -}}
```

`deploy/charts/lumini-service/templates/deployment.yaml`:

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: {{ include "lumini-service.name" . }}
  labels:
    {{- include "lumini-service.labels" . | nindent 4 }}
spec:
  replicas: {{ .Values.replicaCount }}
  selector:
    matchLabels:
      app.kubernetes.io/name: {{ include "lumini-service.name" . }}
  template:
    metadata:
      labels:
        {{- include "lumini-service.labels" . | nindent 8 }}
    spec:
      containers:
        - name: {{ include "lumini-service.name" . }}
          image: "{{ .Values.image.repository }}:{{ .Values.image.tag }}"
          imagePullPolicy: {{ .Values.image.pullPolicy }}
          ports:
            - name: http
              containerPort: {{ .Values.containerPort }}
            {{- if .Values.managementPort }}
            # Health only. No Service/Ingress targets this port (see values.yaml).
            - name: management
              containerPort: {{ .Values.managementPort }}
            {{- end }}
          env:
            # Kestrel listens on both ports; ManagementPort tells ServiceDefaults
            # which one may answer /health & /alive.
            - name: ASPNETCORE_HTTP_PORTS
              value: "{{ .Values.containerPort }}{{ if .Values.managementPort }};{{ .Values.managementPort }}{{ end }}"
            {{- if .Values.managementPort }}
            - name: ManagementPort
              value: "{{ .Values.managementPort }}"
            {{- end }}
            {{- range $k, $v := .Values.env }}
            - name: {{ $k }}
              value: "{{ $v }}"
            {{- end }}
          {{- if .Values.envFromSecrets }}
          envFrom:
            {{- range .Values.envFromSecrets }}
            - secretRef:
                name: {{ . }}
            {{- end }}
          {{- end }}
          {{- if .Values.probes.enabled }}
          livenessProbe:
            httpGet:
              path: {{ .Values.probes.livenessPath }}
              port: {{ .Values.managementPort | default .Values.containerPort }}
            initialDelaySeconds: 10
            periodSeconds: 15
          readinessProbe:
            httpGet:
              path: {{ .Values.probes.readinessPath }}
              port: {{ .Values.managementPort | default .Values.containerPort }}
            initialDelaySeconds: 5
            periodSeconds: 10
          {{- end }}
          resources:
            {{- toYaml .Values.resources | nindent 12 }}
```

`deploy/charts/lumini-service/templates/service.yaml`:

```yaml
apiVersion: v1
kind: Service
metadata:
  name: {{ include "lumini-service.name" . }}
  labels:
    {{- include "lumini-service.labels" . | nindent 4 }}
spec:
  type: {{ .Values.service.type }}
  selector:
    app.kubernetes.io/name: {{ include "lumini-service.name" . }}
  ports:
    - port: {{ .Values.service.port }}
      targetPort: {{ .Values.containerPort }}
      {{- if and (eq .Values.service.type "NodePort") .Values.service.nodePort }}
      nodePort: {{ .Values.service.nodePort }}
      {{- end }}
```

> The Service targets `containerPort` only. `managementPort` appears in neither the
> Service nor the Ingress — that is what keeps `/health` and `/alive` off the public
> edge while kubelet still probes them inside the pod (§7).

`deploy/charts/lumini-service/templates/ingress.yaml`:

```yaml
{{- if .Values.ingress.enabled }}
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: {{ include "lumini-service.name" . }}
  labels:
    {{- include "lumini-service.labels" . | nindent 4 }}
spec:
  ingressClassName: {{ .Values.ingress.className }}
  rules:
    - host: {{ .Values.ingress.host | quote }}
      http:
        paths:
          - path: {{ .Values.ingress.path }}
            pathType: Prefix
            backend:
              service:
                name: {{ include "lumini-service.name" . }}
                port:
                  number: 80
{{- end }}
```

### 4.2 Per-service values

`deploy/values/access-dev.yaml` — Access is **internal-only**, so it has no
ingress; the BFF reaches it via cluster DNS (see §4.3):

```yaml
# image.repository / image.tag are injected by the pipeline (--set).
replicaCount: 1

ingress:
  enabled: false        # internal-only; reached via http://access.lumini-dev.svc

env:
  ASPNETCORE_ENVIRONMENT: Dev           # a deployed environment, not ASP.NET's
                                        # "Development" (see §7)
  CallerToken__Audience: "lumini:access"                # this service's own audience
  CallerToken__AdditionalAudiences__0: "lumini:customer" # forwarded by Customer; counts on
                                                         # the authorization resource only
  # No secrets here — every one of them arrives in a Secret below.

# Secrets created by Bootstrap DEV, mounted as env vars. Each key is a .NET
# configuration path:
#   access-db        ConnectionStrings__Access       -> GetConnectionString("Access")
#   caller-token     CallerToken__Issuer/SigningKey  -> the token Access validates
#   access-admin     PlatformAdministrator__Password -> the seeded admin's first password
#   messaging        ConnectionStrings__messaging    -> the broker it publishes to
envFromSecrets:
  - access-db
  - caller-token
  - access-admin
  - messaging
```

> **Secrets come from k8s Secrets, not from deploy values.** Helm values carry
> only deployment-shaping settings (ports, ingress, behaviour env) plus the
> *names* of the Secrets to mount (`envFromSecrets`). The Access connection
> string is composed by the Bootstrap DEV pipeline from
> `postgres-password` (secrets-dev) and stored in the `access-db`
> Secret — so the password stays out of the repo and out of deploy values. The
> same holds for the signing key and the administrator's first password.

`deploy/values/customer-dev.yaml` — Customer is internal-only too, shaped like Access:
`CallerToken__Audience: "lumini:customer"`, `Services__accessapi__http__0: "access:80"`
(it asks Access for the gate's facts on a cache miss), and the `customer-db`,
`caller-token` and `messaging` Secrets.

`deploy/values/notifications-dev.yaml` — Notifications is internal-only: its HTTP API, the
email templates (spec 026), is reached only through the BFF, so no ingress. It sets
`CallerToken__Audience: "lumini:notifications"`, `Services__accessapi__http__0: "access:80"`,
the SMTP server (Mailpit, §3.5) and `Email__From` (`Lumini <no-reply@lumini.local>`), and
mounts `notifications-db`, `caller-token`, `messaging` and `notifications-cache`. Its first
deploy is queued by hand after the Terraform apply and a "Bootstrap DEV" run, and waits for a
"Permit" on the `dev` environment.

`deploy/values/platform-dev.yaml` — the two BFFs, Platform's and Quant's, are the
only exposed services, each through the Traefik ingress on its own host. Platform's
is published over HTTPS there, and nowhere else: the Service keeps the chart default
`ClusterIP`.

```yaml
replicaCount: 1

ingress:
  enabled: true
  className: traefik
  host: <dev host>
  path: /
  tls:
    enabled: true
    secretName: ""        # Traefik's self-signed default certificate, see below

env:
  ASPNETCORE_ENVIRONMENT: Dev                     # see §7 — keeps the WASM debugging
                                                  # proxy off this public pod
  Services__accessapi__http__0: "access:80"       # BFF -> Access mapping (see §4.3)
  Services__customerapi__http__0: "customer:80"   # BFF -> Customer, the same way

# Secrets created by Bootstrap DEV:
#   bff-db         ConnectionStrings__bff -> sessions + Data Protection keys. The BFF
#                                            refuses to start without it.
#   caller-token   CallerToken__*         -> what it mints for Access, which mounts
#                                            the same Secret.
envFromSecrets:
  - bff-db
  - caller-token
```

> **Why no node port.** A k8s `Ingress` routes by HTTP Host header on the
> controller's ports (Traefik: 80/443) and cannot carry a port of its own. The BFF
> used to be published a second time as a `LoadBalancer` Service on `:8080`, over
> plain HTTP. That port is gone: the browser now sends its session token as a
> bearer on every request, and over plain HTTP that token - and the password before
> it - is readable by anybody on the path. After the first rollout without it,
> `kubectl -n lumini-dev get svc platform` shows `TYPE=ClusterIP`; **close port 8080
> on the VM firewall** then, since nothing listens there any more.

> The DB password is never in plain values — even in dev it lives in the `bff-db`
> and `access-db` Kubernetes `Secret`s referenced via `envFromSecrets`, built by
> the bootstrap pipeline from the `secrets-dev` variable group.

> **The BFF is stateful now.** It holds sessions and Data Protection keys in the
> `bff` schema, so `ConnectionStrings__bff` must exist in the cluster *before* the
> next Platform rollout — `AddBffInfrastructure` throws at startup without it.
> Run Bootstrap DEV (§3.2) once after this change; it is idempotent.

> **Signing in needs TLS in front of this pod.** Nothing in the browser refuses
> plain HTTP any more - the session token lives in `localStorage` and is sent as
> `Authorization: Bearer`, which works on any origin. So what keeps the password
> and the token off the wire is that the BFF is reachable nowhere but through TLS.
>
> Traefik - which k3s ships and which already holds `:80` and `:443` on the node -
> terminates TLS for `ingress.host`. **Sign in at `https://<host>`.** The pod itself
> still speaks plain HTTP behind it, which is fine: the app registers no HTTPS
> redirection, so there is no redirect loop behind the proxy.
>
> ⏳ `ingress.tls.secretName` is empty, so Traefik serves its **self-signed default
> certificate**: every first visit warns. A trusted certificate goes into a Secret named
> here. It cannot come from Let's Encrypt over HTTP-01: the host is only in the internal
> DNS and resolves to a private address, so Let's Encrypt can neither resolve nor reach
> it. The options left are DNS-01 against the `sharpminds.com` zone (TransIP), a
> certificate the company already holds, or an internal CA - see
> `docs/Architecture/05-BFF-Topology.md`. Nothing beyond dev should be published on the
> default certificate.

`deploy/values/quant-dev.yaml` — Quant's BFF (spec Q-004), the release `quant`, deployed by
the `Quant` pipeline. Like Platform's, it is reachable only through the Traefik ingress over
HTTPS, on a host of its own - `quant-vkalyniukkuber.sharpminds.com` - so its pages sit at the
root of their own origin (DEC-18); the Service keeps the chart default `ClusterIP`.

```yaml
replicaCount: 1

ingress:
  enabled: true
  className: traefik
  host: quant-vkalyniukkuber.sharpminds.com
  path: /
  tls:
    enabled: true
    secretName: ""        # Traefik's self-signed default certificate

env:
  ASPNETCORE_ENVIRONMENT: Dev   # see §7 - keeps the WASM debugging proxy off this pod
```

No `Services__*` and no `CallerToken__*`: Quant calls no backend service and holds no token.
It mounts one Secret, `quant-cache` (`envFromSecrets`), the cache user that may read its
application context and nothing else (spec Q-058); the chart's `secretRef` is not optional, so
Quant deploys only where Bootstrap DEV has created that Secret.
`managementPort` stays at the chart default, so `/health` and `/alive` answer only inside the
pod (§7); through the ingress they answer 404 with Quant's "Page not found" page. The
self-signed certificate is acceptable here because Quant carries no password, no bearer and
no cookie; a trusted one comes with the public launch.

> **Prerequisite: the internal DNS record.** The host needs an internal-DNS A record
> `quant-vkalyniukkuber.sharpminds.com` pointing at the node's private address (the same as
> Platform's host), created by hand by the owner of the `sharpminds.com` internal zone,
> outside this repository. A single-label sibling of Platform's host, not a subdomain of it,
> so a `*.sharpminds.com` certificate would cover both. Helm installs the Ingress without the
> record; only a browser cannot reach the host until it exists. Until then, check it with
> `curl -ki --resolve quant-vkalyniukkuber.sharpminds.com:443:<node private address>
> https://quant-vkalyniukkuber.sharpminds.com/`.

`deploy/values/leadgen-dev.yaml` - LeadGen's BFF (specs LG-004, LG-006), the release `leadgen`,
deployed by the `LeadGen` pipeline. Reachable only through the Traefik ingress over HTTPS, on the
host `leadgen-vkalyniukkuber.sharpminds.com`, with the same ingress shape as `quant-dev.yaml`
(`replicaCount: 1`, `ingress` on `traefik`, `tls.secretName: ""`, `ASPNETCORE_ENVIRONMENT: Dev`).
Since LG-006 it signs people in, so it is wired like Platform's BFF:

```yaml
env:
  Services__accessapi__http__0: "access:80"               # BFF -> Access (see 4.3)
  Services__leadgensearchapi__http__0: "leadgensearch:80" # BFF -> LeadGenSearch, the same way
  CallerToken__ServiceName: "leadgen"                     # its startup check, as lumini:leadgen
envFromSecrets:
  - bff-db          # ConnectionStrings__bff: the shared bff schema, sessions + Data Protection
  - caller-token    # CallerToken__Issuer/SigningKey, the same Secret every service mounts
```

`Bff:ApplicationId` (`a2000000-0000-0000-0000-000000000003`) is in the BFF's `appsettings.json`.
Nothing in these values reaches the WASM client. Both Secrets already exist where Platform's BFF
runs; elsewhere, run "Bootstrap DEV" first. **Rollout order:** Access with
`CallerToken__ServiceIssuers__1: "lumini:leadgen"` in `access-dev.yaml` first - otherwise
Access refuses the startup check and the LeadGen pod stops after its retry deadline - then
the LeadGen BFF. `/health` and `/alive` answer only on the management port inside the pod.
The empty `tls.secretName` serves Traefik's self-signed certificate, which is no longer
acceptable for anything but dev: deployed sign-in and search stay off for the pilot until the
gate in 4.4 is recorded.

> **Prerequisite: the internal DNS record.** An internal-DNS A record
> `leadgen-vkalyniukkuber.sharpminds.com` pointing at the node's private address, created by
> hand by the owner of the `sharpminds.com` internal zone, as for Quant's host. Helm installs
> the Ingress without it; only a browser cannot reach the host until it exists. Until then,
> use `curl -ki --resolve leadgen-vkalyniukkuber.sharpminds.com:443:<node private address>
> https://leadgen-vkalyniukkuber.sharpminds.com/`.

`deploy/values/leadgensearch-dev.yaml` - the LeadGenSearch service (spec LG-004), the release
`leadgensearch`, deployed by the `LeadGenSearch` pipeline: `replicaCount: 1`,
`ingress.enabled: false` (in-cluster only, through the k8s Service) and
`ASPNETCORE_ENVIRONMENT: Dev`, with `CallerToken__Audience: lumini:leadgensearch` and
`Services__accessapi__http__0: access:80`; `envFromSecrets` mounts `leadgensearch-db`,
`caller-token`, `messaging`, `leadgensearch-cache` and `leadgensearch-places` (the Google Places
API key, `Places__ApiKey`; absent, searches fail as the source being unavailable).

### 4.3 BFF → Access: service discovery in k3s

The BFF proxies API calls to internal services via **YARP + .NET service
discovery**. Its YARP cluster destination is the logical name `http://accessapi`
(`appsettings.json`), resolved at request time by
`AddServiceDiscoveryDestinationResolver()` (`Program.cs`). The Access SDK clients
the BFF calls directly (`credentials`, `active-organization`) use the same name
(`ConfigureAuth.AccessAddress`).

Under the Aspire **AppHost**, that name resolves automatically: the AppHost
registers the API as `accessapi` and `platformbff.WithReference(accessApi)`
injects `services__accessapi__http__0` into the BFF. **In k3s there is no
AppHost**, so nothing injects that mapping — service discovery would fall through
to a literal DNS lookup of host `accessapi`, which does not exist (our k8s
Service is named `access`, after the Helm release).

The fix is to inject the same mapping the AppHost would, as a pod env var in
`platform-dev.yaml`:

```yaml
env:
  Services__accessapi__http__0: "access:80"
```

- `accessapi` — the logical name YARP asks for (the Aspire resource name).
- `access:80` — the target: the access k8s **Service** name and its port.
  Both pods share namespace `lumini-dev`, so the short name `access` resolves
  via cluster DNS; `:80` is the Service port (which forwards to container `8080`).

> The mapping is resolved **lazily, per request** — so the BFF starts and becomes
> Ready independent of whether Access is up. A missing Access surfaces only
> when an `/api/users/...` request is proxied, not at BFF startup.
>
> **Convention for new services:** every internal service the BFF calls needs one
> `Services__<aspire-name>__http__0: "<k8s-service>:<port>"` entry here, mirroring
> the AppHost's `WithReference` wiring.

### 4.4 LeadGen pilot gate: trusted TLS and effective deadlines

Spec LG-006, rules 10 and 14. LeadGen takes passwords and session bearers, and a search can
keep a request open for minutes. Two facts decide whether that is safe on a deployed host, and
neither is in this repository: the certificate the ingress serves, and the deadlines the
installed ingress controller applies. Unit tests prove neither. So before deployed sign-in or
search is enabled for the pilot, the **release operator** performs the checks below and
records the results. They are deployment inputs: planning, implementation and local runs do
not wait for them, and nothing here may be filled in without performing the check.

**Trusted TLS (rule 14).** The chart's inputs are `ingress.host`, `ingress.tls.enabled` and
`ingress.tls.secretName`; the chart never creates the Secret.

1. Obtain a certificate whose SAN covers the host (`leadgen-vkalyniukkuber.sharpminds.com` in
   dev) from a source the pilot browsers trust. HTTP-01 is not available for an internal-only
   host; see the options under Platform's values above.
2. Create the Secret, type `kubernetes.io/tls`, in the release's namespace:
   `kubectl -n lumini-dev create secret tls <secret> --cert=<chain.pem> --key=<key.pem>`,
   with the full chain (leaf first, then intermediates) in `<chain.pem>`.
3. Set `ingress.tls.secretName: "<secret>"` in the environment's overlay and deploy.
4. Verify through the ingress, not the pod:
   - `kubectl -n lumini-dev get secret <secret> -o jsonpath='{.type}'` answers `kubernetes.io/tls`;
   - `openssl s_client -connect <host>:443 -servername <host> -showcerts </dev/null` shows the
     certificate from the Secret (not Traefik's default), the full chain, and
     `Verify return code: 0 (ok)`; piping the leaf to
     `openssl x509 -noout -subject -issuer -enddate -ext subjectAltName` shows the host in the
     SAN and the expiry;
   - every supported pilot browser opens `https://<host>/` with no certificate warning.
5. Record the Secret's namespace and name, who provisions and renews it, the expiry, and who
   verified it when.

An empty `secretName` or the self-signed default certificate is never a passed check.

**Effective deadlines (rule 10).** The layers inside the cluster are configured in code: the
LeadGenSearch backend's search default is 120 seconds, the BFF's `leadgensearch` proxy cluster
has a 180-second activity timeout (no bytes for that long), and LG-007's browser Search client
waits 210 seconds. An activity timeout is not a total deadline. The ingress controller in front
of them is the unknown: every finite response or response-header deadline on the path from the
browser to the BFF pod must allow **at least 240 seconds**, or be an intentional unlimited
setting that is recorded as such. The 240 seconds is a proposed operational margin, not a
measured search duration. The chart sets no timeout and has no input for one; do not add an
annotation to the values to change this.

1. Read the installed controller and its effective settings:
   - `kubectl -n kube-system get deploy traefik -o jsonpath='{.spec.template.spec.containers[0].image}'`
     for the version, and `...containers[0].args}'` for the entry point flags, among them any
     `--entrypoints.websecure.transport.respondingTimeouts.*` and
     `--serversTransport.forwardingTimeouts.*`;
   - `kubectl -n kube-system get helmchartconfig traefik -o yaml` for k3s overrides, if any;
   - `kubectl get serverstransports.traefik.io -A` and
     `kubectl -n lumini-dev get ingress leadgen -o yaml` for per-route transports or
     annotations.
   An unset value takes the default of the installed version: read it from that version's
   documentation and record it with the version, rather than assuming one.
2. Check the result against 240 seconds for each layer between the browser and the pod (the
   node firewall or any load balancer in front of Traefik included).
3. Prove it with a delayed response through the actual entry point, with no paid provider
   call: a temporary pod that answers after 200 seconds (for example a pinned image with
   `python3` running a handler that sleeps 200 seconds before writing `200 OK`), a temporary
   ClusterIP Service and a temporary Ingress on the same host, class and TLS Secret with a
   path no application serves, such as `/delay-check`. Then
   `curl -sS -o /dev/null -w '%{http_code} %{time_total}\n' --max-time 300 https://<host>/delay-check`
   must answer `200` after about 200 seconds, not a 504 or a reset. Delete the pod, Service
   and Ingress afterwards. The BFF's own 180-second activity timeout is covered by its unit
   tests, not by this check.
4. Record the controller version, each effective deadline and where it was read, and the
   delayed check's result, who ran it and when.

**Record.** Kept with the release that enables the pilot; until a check is performed its value
is `pending`, never a placeholder that reads as done:

| Item | Value |
| --- | --- |
| TLS Secret (namespace/name) | pending |
| Provisioning and renewal owner | pending |
| Hostname/SAN, chain, browser trust verified (who, when, browsers) | pending |
| Traefik version and effective response/header deadlines | pending |
| Delayed-response check (result, who, when) | pending |

---

## 5. Pipeline change

The Build stage and per-env registry push are unchanged. Only the deploy step in
[`pipelines/templates/container-deploy-stage.yml`](../../pipelines/templates/container-deploy-stage.yml)
changes — the `Deploy (placeholder)` step becomes a real Helm install.

Add two template parameters (`releaseName`, `namespace`) and replace the
placeholder step:

```yaml
- script: |
    set -euo pipefail
    helm upgrade --install "$RELEASE" deploy/charts/lumini-service \
      --namespace "$NS" --create-namespace \
      -f deploy/values/$RELEASE-${{ parameters.environmentSlug }}.yaml \
      --set image.repository="$DOCKER_SERVER/$CONTAINER_REPOSITORY" \
      --set image.tag="$IMAGE_TAG" \
      --wait --timeout 10m --debug
  displayName: Deploy to k3s (Helm)
  env:
    KUBECONFIG: /etc/rancher/k3s/k3s.yaml
    RELEASE: ${{ parameters.releaseName }}
    NS: ${{ parameters.namespace }}
    DOCKER_SERVER: $(docker-registry-server)
    CONTAINER_REPOSITORY: $(containerRepository)
    IMAGE_TAG: $(imageTag)
```

Then pass the new parameters from `pipelines/access.yml`:

```yaml
  - template: templates/container-deploy-stage.yml
    parameters:
      stageName: DeployDev
      displayName: Deploy to dev
      environmentSlug: dev
      variableGroup: docker-registry-dev
      deployEnvironment: dev          # ADO environment = tier (shared); not the k8s namespace
      releaseName: access
      namespace: lumini-dev
      dependsOn: [Build]
```

Notes:
- `--wait --timeout 10m` blocks until pods are Ready (readiness probe passes), so
  a broken image fails the stage instead of silently leaving a crash-looping pod.
- **There is no `--atomic`, on purpose.** A failed rollout is still rolled back,
  but by a separate step that runs *after* the diagnostics step. `--atomic` rolls
  back inside the `helm upgrade` command, which deletes the pod that failed — so
  the diagnostics step would arrive to find the healthy pod that survived and
  report on that instead, and the actual failure would be unexplainable. Nothing
  is exposed in between: a rollout that never became ready never took traffic, and
  the previous pods keep serving until the rollback.
- The rollback step skips a **first install**, which has no earlier revision to
  return to. The failed release is left standing to be looked at rather than
  uninstalled silently.
- The image was already pushed to the dev registry by the prior step in the same
  stage, and the node's `registries.yaml` (§2.1) lets k3s pull it.

---

## 6. Reflect `deploy/` in the solution

Per the CLAUDE.md convention (*solution folders mirror physical folders*), add
the new top-level `deploy/` folder and its files to `Lumini.slnx` at the same
relative paths once the chart is committed.

---

## 7. Health probes on the management port

Health exposure is a **port** concern, not an **environment** concern. Every
deployed service maps `/health` and `/alive` in every environment, but answers them
only on a management port that nothing publishes.

`MapDefaultEndpoints` in
[`src/Host/Kmg.Lumini.ServiceDefaults/Extensions.cs`](../../src/Host/Kmg.Lumini.ServiceDefaults/Extensions.cs):

```csharp
var managementPort = ManagementPort.Read(app.Configuration);

app.MapHealthChecks("/health")
    .RequireManagementPort(managementPort);

app.MapHealthChecks("/alive", new HealthCheckOptions { Predicate = r => r.Tags.Contains("live") })
    .RequireManagementPort(managementPort);
```

`RequireManagementPort`
([`ManagementPort.cs`](../../src/Host/Kmg.Lumini.ServiceDefaults/ManagementPort.cs))
wraps the endpoint's delegate and returns **404** unless the request arrived on that
port. The check is on `HttpContext.Connection.LocalPort`, not the `Host` header, so a
forged header on the public port cannot reach it. A `null` port — no `ManagementPort`
configured, as in a local run or under the Aspire AppHost — leaves the endpoints on
the app's normal port, exactly as before.

How the two ports come to exist (§4.1):

| | App port (8080) | Management port (8081) |
|---|---|---|
| Chart value | `containerPort` | `managementPort` |
| Opened by Kestrel | `ASPNETCORE_HTTP_PORTS: "8080;8081"` — one env var lists both | same env var |
| Named to the app | — | `ManagementPort: "8081"`, so it knows which is which |
| Published by the Service / Ingress | **Yes** | **No** |
| Probed by kubelet | No | **Yes** (`livenessProbe` / `readinessProbe`) |

Setting `managementPort: ""` folds health back onto the app port (single-port mode) —
useful for a host that cannot open a second port, at the cost of public exposure.

### Why the app environment is `Dev`, not `Development`

Because health no longer depends on it, pods run with `ASPNETCORE_ENVIRONMENT=Dev`
(§4.2). `Dev` is not ASP.NET's magic `Development`, so `IsDevelopment()` is false and
dev-only middleware stays off — notably `app.UseWebAssemblyDebugging()` in the BFF
([`Program.cs`](../../src/Platform/Kmg.Lumini.Platform.Bff/Program.cs)), which would
otherwise expose the Blazor WASM debugging proxy on the pod that the public ingress forwards to.
The developer exception page is off too, so unhandled exceptions return a bare 500 —
the detail is in the pod logs (`kubectl -n lumini-dev logs deploy/<service>`).

Convention for the other tiers: `Stg` and `Prod`. Per-environment config overrides can
land in `appsettings.Dev.json` next to `appsettings.json`; none is needed today.

> **Coverage:** the port rule is unit-tested in
> [`test/Host/Kmg.Lumini.ServiceDefaults.UnitTests`](../../test/Host/Kmg.Lumini.ServiceDefaults.UnitTests) —
> see the Host-zone note in [08-Testing-Strategy.md](../Architecture/08-Testing-Strategy.md).

---

## 8. Verify and troubleshoot

```bash
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml

# rollout
kubectl -n lumini-dev get pods,svc,ingress
helm -n lumini-dev list
kubectl -n lumini-dev rollout status deploy/access

# logs / events
kubectl -n lumini-dev logs deploy/access
kubectl -n lumini-dev describe pod -l app.kubernetes.io/name=access

# app traffic, from inside the cluster (the Service publishes 8080 only)
kubectl -n lumini-dev run curl --rm -it --image=curlimages/curl --restart=Never -- \
  curl -s http://access.lumini-dev.svc/api/organizations

# health lives on the management port, which no Service publishes (§7) —
# reach it by forwarding straight to the pod
kubectl -n lumini-dev port-forward deploy/access 8081:8081 &
curl -s localhost:8081/health && curl -s localhost:8081/alive
```

| Symptom | Likely cause | Fix |
|---|---|---|
| `ImagePullBackOff` | Node can't reach/auth the private registry | Recheck `/etc/rancher/k3s/registries.yaml` (§2.1) — host key must match `image.repository`; restart k3s |
| Pull error `http: server gave HTTP response to HTTPS client` | Registry is plain HTTP but containerd tried HTTPS | Add the `mirrors` + `http://` endpoint in `registries.yaml` (§2.1), restart k3s |
| Pod `Running` but never `Ready` | Probe gets 404 | The probe port and the app's `ManagementPort` must be the same number. Check the pod: `ASPNETCORE_HTTP_PORTS` must list it (`"8080;8081"`) and `ManagementPort` must equal it (§7) |
| `/health` returns 404 from outside the cluster | Working as designed | Health is only on the management port, which is not published. Use `kubectl port-forward` (above), not the Service |
| Helm step: `KUBECONFIG ... permission denied` | Agent user can't read kubeconfig | Apply §2.2 (`write-kubeconfig-mode=0644`) |
| Platform pod `CrashLoopBackOff` right after start | No `ConnectionStrings__bff` | The `bff-db` Secret is missing from the namespace, or `envFromSecrets` does not list it. Run Bootstrap DEV (§3.2) and re-deploy |
| Every proxied call answers 401 | BFF and Access disagree about the caller token | Both mount the one `caller-token` Secret. Check it exists and that both pods see the same `CallerToken__SigningKey`; re-run Bootstrap DEV (§3.2) after rotating it |
| Sign-in succeeds, the next request is signed out | The token was not stored or not sent | Check `localStorage.getItem('lumini.session')` in the console after signing in, and that requests to `/auth/*` and `/api/*` carry `Authorization: Bearer`. A browser that blocks site storage cannot keep a session (§4.2) |
| `http://<node>:8080` no longer answers | By design | The BFF is published only through the HTTPS ingress (§4.2). Use `https://<ingress.host>`, and close 8080 on the VM firewall |
| Sign-in refuses the seeded administrator | It never got a first password | `PlatformAdministrator__Password` (the `access-admin` Secret) was absent at startup, or below policy — Access logs a warning and starts anyway. Set it and restart the Access pod |
| Service can't reach DB | Wrong host / schema / credentials | The connection string comes from the `access-db` Secret (not deploy values); it targets `Host=postgres` in-namespace with the per-service `Search Path` schema. Both it and the `postgres` Secret are built from the same `postgres-password`, so re-run Bootstrap DEV (§3) if they drift |
| `/api/subscriptions` answers 500, the Customer log names Access's status | Customer could not get the caller's context or an ancestry from Access on a cache miss: Access is down, or refused the forwarded token - Access's overlay lacks `CallerToken__AdditionalAudiences__0: "lumini:customer"` | Check the Access pod and its overlay, then retry; a refusal here is a configuration error, never a permission one |
| Ingress host not resolving | DNS/hosts not pointing at the node | Point the dev host at the node IP (local DNS or `/etc/hosts`) |
```
