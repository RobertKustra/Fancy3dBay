# Fancy3DBay

Intake system for 3D printing orders. Customers register, wait for operator approval and upload 3D models (STL, OBJ, 3MF). The operator reviews the queue, downloads models, prints them on their own printers and records the outcome.

Printers are not integrated yet: the operator prints manually and updates the job status.

## Status

| Area | State |
| --- | --- |
| API: domain, use cases, PostgreSQL persistence, model storage, REST endpoints | Done |
| API: container images (api and migrations), CI | Done |
| Authentication with Keycloak (realm file, role mapping, audience check) | Done |
| Web UI (login, upload, job lists, operator queue, customer approvals) | Done, not yet tested in a browser against the full stack |
| Keycloak image with the realm baked in (`identity/Dockerfile`), CI | Done |
| Helm charts `sandbox-fancy3dbay-api` (with migration Job and model volume), `-web` and `-keycloak` in `sandbox-helm-charts` | Written, `helm lint` passes, not yet deployed |
| Environment values and Flux wiring (`sandbox-env-values`, `sandbox-cluster-config`), PostgreSQL, ingress | Not started |
| End-to-end check in a browser and on Minikube | Not started |

## Architecture

### System context

```mermaid
flowchart LR
    customer([Customer])
    operator([Operator])

    subgraph k8s[Kubernetes]
        ingress[Ingress<br/>one host]
        web[3d-printer-web<br/>React SPA on nginx]
        api[3d-printer-api<br/>ASP.NET Core]
        pg[(PostgreSQL)]
        pvc[(Volume<br/>model files)]
        kc[Keycloak<br/>OIDC provider]
        mig[Migration Job<br/>EF Core bundle]
    end

    customer --> ingress
    operator --> ingress
    ingress -- "/" --> web
    ingress -- "/api" --> api
    web -. "OIDC login" .-> kc
    api -- "validates JWT" --> kc
    api --> pg
    api --> pvc
    mig --> pg
```

- One host: the ingress routes `/` to the web app and `/api` to the API, so the browser needs no CORS.
- The API holds no secrets in the image. The connection string and other settings arrive as environment variables.
- Schema changes are applied by a separate migration Job before a new API version rolls out, never at API start-up.

### API: Onion Architecture

The API follows Onion Architecture. Dependencies point inwards only: the core knows nothing about databases, HTTP or the file system.

```mermaid
flowchart TB
    api[Fancy3DBay.Api<br/>composition root, endpoints, auth] --> app
    infra[Fancy3DBay.Infrastructure<br/>EF Core, file storage] --> app
    api --> infra
    app[Fancy3DBay.Application<br/>use cases, ports] --> domain[Fancy3DBay.Domain<br/>entities, rules, repository interfaces]
```

| Layer | Depends on | Responsibility |
| --- | --- | --- |
| `Fancy3DBay.Domain` | nothing | `Customer` and `PrintJob` entities, status transition rules, `ModelFile` value object, repository interfaces, `IUnitOfWork` |
| `Fancy3DBay.Application` | Domain | `CustomerService` and `PrintJobService` use cases, DTOs, upload rules (`ModelFileRules`), ports (`IFileStorage`, `ICurrentUser`) |
| `Fancy3DBay.Infrastructure` | Application | `AppDbContext`, entity mappings and migrations, repository implementations, `PvcFileStorage` |
| `Fancy3DBay.Api` | Application, Infrastructure | Minimal API endpoints, dependency injection, JWT authentication, problem-details error mapping, health checks |

Rules that keep the layers apart:

- Entities have no persistence attributes. Mappings live in Infrastructure (`IEntityTypeConfiguration<T>`).
- Domain and Application must not reference EF Core, ASP.NET Core or Npgsql. Architecture tests (NetArchTest) fail the build if they do.
- Use cases are plain classes. There is no mediator library.
- Authorization rules (operator only, owner only, approved customers only) are enforced in the use cases, not in the endpoints, so they hold for every caller.
- Time comes from `TimeProvider`, which keeps the use cases testable.

### Domain model

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Pending: first login
    Pending --> Approved: operator approves
    Pending --> Rejected: operator rejects
```

Only approved customers can upload models.

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Submitted: customer uploads
    Submitted --> Accepted: operator accepts
    Submitted --> Rejected: operator rejects (reason)
    Accepted --> Printed: operator marks printed
    Accepted --> Rejected: operator rejects (reason)
```

### Upload flow

```mermaid
sequenceDiagram
    participant C as Customer
    participant A as API
    participant S as File storage
    participant D as PostgreSQL

    C->>A: POST /api/print-jobs (multipart)
    A->>A: customer approved? extension and file header valid?
    A->>S: stream file (temp file, then atomic move)
    S-->>A: size and SHA-256
    alt too large or invalid title
        A->>S: delete file
        A-->>C: 413 / 409
    else accepted
        A->>D: insert print job (storage key, size, hash)
        A-->>C: 201 Created
    end
```

### File storage

The database stores an opaque storage key (for example `models/<id>`), the size, the content type and the SHA-256 of each model, never a path. Only `PvcFileStorage` touches the file system, behind the stream-based `IFileStorage` port.

Models live on a volume mounted at `Storage__RootPath`. Moving to S3-compatible storage later means adding one implementation of `IFileStorage` and copying the existing files once. The domain and use cases stay unchanged.

A single volume with `ReadWriteOnce` limits the API to one replica. That is acceptable for the first version.

### Identity and access

Keycloak is the identity provider. The API trusts only tokens that Keycloak signed, so it needs no user database of its own.

```mermaid
sequenceDiagram
    participant B as Browser (SPA)
    participant K as Keycloak
    participant A as API

    B->>K: sign in or register (authorization code + PKCE)
    K-->>B: access token (audience fancy3dbay-api, realm roles)
    B->>A: PUT /api/customers/me (Bearer token)
    A->>A: validate signature, issuer, audience
    A-->>B: customer, status Pending
```

- **Realm:** [identity/fancy3dbay-realm.json](identity/fancy3dbay-realm.json) defines the `fancy3dbay` realm: self-registration with the email as username, a public `fancy3dbay-web` client with PKCE, the realm role `operator` and an audience mapper that adds `fancy3dbay-api` to access tokens. It contains no users.
- **Customers:** anyone can register. A new customer is `Pending` in the API until an operator approves them, so a registered user can sign in but cannot upload.
- **Operators:** the realm file creates one operator, `OPERATOR_EMAIL` (default `operator@fancy3dbay.local`) with the password from `OPERATOR_PASSWORD`, when the realm is first imported. The user must change the password at the first login. Keycloak does not re-import an existing realm, so later starts leave the user alone. If `OPERATOR_PASSWORD` is not set, the operator has no usable password; set it before the first start. Further operators are created in the Keycloak admin console with the `operator` realm role. `make keycloak-dev` sets the password to `operator`.
- **Role mapping:** Keycloak sends roles in the nested `realm_access.roles` claim. The API turns them into flat `role` claims when a token is validated.
- **Audience:** the API rejects tokens that were not issued for `fancy3dbay-api`.
- **Production values:** the redirect URIs in the realm file point to `http://localhost:5173`. Add the real host before deploying, and configure SMTP and email verification (`verifyEmail` is off).

### Concurrency

`customers` and `print_jobs` use PostgreSQL's `xmin` as a concurrency token. If two requests change the same row, the second fails with `409 Conflict` instead of overwriting the first.

### Web app

A single-page app that talks only to the API and to Keycloak.

| Route | Who | What |
| --- | --- | --- |
| `/` | signed-in user | Redirects operators to the queue and everyone else to their models |
| `/jobs` | customer | Account status, upload form (approved customers only), own models with status and rejection reason, download |
| `/operator/queue` | operator | Open jobs: download, accept, reject with a reason, mark printed |
| `/operator/customers` | operator | Pending registrations: approve or reject |

Signed-out visitors see a sign-in prompt. Operator pages show a warning to customers. This only hides what the user cannot use; the API enforces access.

```text
src/
├── auth/         # OIDC settings, route guards, role reading from the token
├── api/          # OpenAPI document, generated types, client, query hooks
├── pages/        # one component per route
├── components/   # layout, upload form, dialogs
└── test/         # mocked sign-in state, mock API server, fixtures
```

- **Sign-in:** authorization code flow with PKCE through `react-oidc-context`. The access token is renewed in the background and sent as a `Bearer` header.
- **Data:** TanStack Query caches responses. The queue and registrations refresh every 30 seconds and after every action.
- **Runtime settings:** `OIDC_AUTHORITY` and `OIDC_CLIENT_ID` are read from `/config.js`, so the build contains no environment-specific values.
- **Downloads:** models need the bearer token, so the app fetches the file and saves it, instead of linking to it.

#### API client

The web app calls the API through types generated from the API's OpenAPI document, so a changed endpoint or DTO fails the TypeScript build instead of the browser.

```mermaid
flowchart LR
    api[API endpoints and DTOs] -->|make api-openapi| doc[openapi.json]
    doc -->|make web-api-client| types[schema.d.ts]
    types --> client[openapi-fetch client]
```

Both files are committed in `apps/3d-printer-web/src/api`. An API test compares the live document with `openapi.json` and fails when they differ, so a forgotten regeneration is caught in CI. After changing endpoints or DTOs run `make api-client` and commit the result.

`openapi-typescript` needs TypeScript 5, while the app uses TypeScript 7. The generator therefore runs through `npx` with its own TypeScript instead of being a project dependency, so generating needs network access.

## Repository layout

```text
.
├── apps/
│   ├── 3d-printer-api/
│   │   ├── src/
│   │   │   ├── Fancy3DBay.Domain/
│   │   │   ├── Fancy3DBay.Application/
│   │   │   ├── Fancy3DBay.Infrastructure/   # includes EF Core migrations
│   │   │   └── Fancy3DBay.Api/
│   │   ├── tests/
│   │   │   ├── Fancy3DBay.Domain.Tests/
│   │   │   ├── Fancy3DBay.Application.Tests/
│   │   │   ├── Fancy3DBay.Infrastructure.Tests/   # real PostgreSQL via Testcontainers
│   │   │   ├── Fancy3DBay.Api.Tests/              # end-to-end against PostgreSQL
│   │   │   └── Fancy3DBay.ArchitectureTests/
│   │   ├── Dockerfile                       # targets: migrations, runtime
│   │   └── Fancy3DBay.slnx
│   └── 3d-printer-web/
│       ├── src/                             # see "Web app"
│       ├── nginx/                           # server config, runtime config.js
│       └── Dockerfile
├── identity/
│   └── fancy3dbay-realm.json                # Keycloak realm, imported on start
├── .github/workflows/                       # api.yaml, web.yaml (path filtered)
└── Makefile
```

Kubernetes manifests are not kept here. Helm charts, environment values and Flux configuration live in the existing `sandbox-helm-charts`, `sandbox-env-values` and `sandbox-cluster-config` repositories.

## Technology

| Part | Choice |
| --- | --- |
| API | .NET 10 (LTS), ASP.NET Core Minimal APIs |
| Data access | EF Core 10, Npgsql, snake_case naming, Code First migrations |
| Database | PostgreSQL |
| Identity | Keycloak (OIDC), JWT bearer in the API |
| Web | React, TypeScript, Vite, MUI, React Router, TanStack Query, `react-oidc-context`, `openapi-fetch`; served by unprivileged nginx |
| Tests | xUnit v3, Testcontainers, NetArchTest, Vitest, Testing Library, MSW |
| Delivery | Docker, GitHub Actions, GHCR, Kubernetes with Flux |

EF Core is pinned to 10.0.x. EF Core 11 targets .NET 11 and does not run on .NET 10.

## API

All routes need a signed-in user except the health probes. Operator routes return `403` for customers.

| Method and route | Who | Purpose |
| --- | --- | --- |
| `PUT /api/customers/me` | any user | Create the pending registration on first login; later calls return it |
| `GET /api/customers?status=Pending` | operator | List registrations |
| `POST /api/customers/{id}/approve` | operator | Approve a pending customer |
| `POST /api/customers/{id}/reject` | operator | Reject a pending customer |
| `POST /api/print-jobs` | approved customer | Upload a model (multipart: `title`, `notes`, `file`) |
| `GET /api/print-jobs/mine` | customer | Own jobs, newest first |
| `GET /api/print-jobs/queue` | operator | Submitted and accepted jobs, oldest first |
| `GET /api/print-jobs/{id}/model` | owner or operator | Download the model file |
| `POST /api/print-jobs/{id}/accept` | operator | Submitted to Accepted |
| `POST /api/print-jobs/{id}/reject` | operator | Reject with `{ "reason": "..." }` |
| `POST /api/print-jobs/{id}/printed` | operator | Accepted to Printed |
| `GET /health/live`, `GET /health/ready` | anonymous | Probes; `ready` also checks the database |

Errors are returned as problem details: `400` invalid request, `403` forbidden, `404` not found, `409` conflict or invalid transition, `413` file too large.

In Development, and wherever `ApiDocs__Enabled=true` is set (the dev cluster), the OpenAPI document is served at `/api/openapi/v1.json` and Swagger UI at `/api/swagger`. Production leaves both off. In Swagger UI, press Authorize and paste an access token (without the `Bearer` prefix) to call protected endpoints.

Uploads accept `.stl`, `.obj` and `.3mf`. The content type is derived from the extension, and the first bytes of the file must match the format. The default size limit is 100 MB.

## Configuration

The API reads settings from environment variables (use `__` for nested keys).

| Variable | Required | Description |
| --- | --- | --- |
| `ConnectionStrings__DefaultConnection` | yes | , default `fancy3dbay-api`; set it empty to skip the check
| `Auth__Authority` | yes | OIDC issuer URL (the Keycloak realm) |
| `Auth__Audience` | no | Expected token audience; when unset the audience is not validated |
| `Storage__RootPath` | no | Directory for model files, default `/data/models` |
| `Upload__MaxSizeBytes` | no | Maximum model size in bytes, default 104857600 |

The API refuses to start when a required value is missing.

The web image renders `/config.js` at container start, so one image works in every environment:

| Variable | Description |
| --- | --- |
| `OIDC_AUTHORITY` | OIDC issuer URL |
| `OIDC_CLIENT_ID` | OIDC client id of the SPA |

## Development

.NET and Node are not required on the host. The `Makefile` runs all tooling in containers; only Docker is needed.

```bash
make api-test             # build with warnaserror, run all API tests
make web-test             # install, lint, build and test the web app
make api-client           # regenerate openapi.json and the web API types after API changes
make api-image            # build the API image
make api-migrations-image # build the migration image
make web-image            # build the web image
make keycloak-dev         # run Keycloak with the shipped realm on http://localhost:8081 (admin/admin)
```

`make api-test` starts PostgreSQL and Keycloak containers through the host Docker socket (Testcontainers). The Keycloak tests import the shipped realm, sign in real users and check signature, audience and role mapping, so the first run pulls the Keycloak image.

With a local .NET 10 SDK the usual commands work from `apps/3d-printer-api`:

```bash
dotnet build Fancy3DBay.slnx
dotnet test --solution Fancy3DBay.slnx
```

### Database migrations

Migrations live in `Infrastructure/Persistence/Migrations` and are created with the local `dotnet-ef` tool; no running API is needed:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/Fancy3DBay.Infrastructure --output-dir Persistence/Migrations
```

The `migrations` image target packages them as a self-contained EF Core bundle. Run it as a Job before rolling out a new API version:

```bash
docker run --rm \
  -e "ConnectionStrings__DefaultConnection=Host=...;Database=...;Username=...;Password=..." \
  fancy3dbay-api-migrations:dev
```

## Containers and CI

| Image | Source | Port |
| --- | --- | --- |
| `3d-printer-api` | `apps/3d-printer-api/Dockerfile` (default target) | 8080 |
| `3d-printer-api-migrations` | same Dockerfile, `--target migrations` | none; runs once and exits |
| `3d-printer-web` | `apps/3d-printer-web/Dockerfile` | 8080 (`/healthz`) |
| `keycloak` | `identity/Dockerfile` (Keycloak with the realm file) | 8080 |

All images run as a non-root user. The workflows in `.github/workflows` build and test on pull requests to `development` and `main`, and publish images to GHCR on pushes to those branches. Each workflow only runs when its own application changes.

### Quality and security checks

- **Coverage:** the API job prints a merged line and branch coverage summary (ReportGenerator, from the Cobertura files of the test projects) in the job summary; the web job prints the Vitest V8 summary. There is no minimum yet; set one after a few runs.
- **Static analysis:** the .NET build runs the recommended Roslyn analyzers (`AnalysisLevel`, settings in `apps/3d-printer-api/.editorconfig`) with warnings as errors; the web job runs `oxlint`. CodeQL (`codeql.yaml`) scans C#, TypeScript and the workflows on pull requests, on pushes and weekly; results appear under Security, Code scanning.
- **Vulnerable dependencies:** in CI a NuGet Audit advisory fails the build (locally it stays a warning), and `npm audit --audit-level=high` fails the web job. Dependabot opens weekly update PRs for NuGet, npm, Docker and GitHub Actions; NuGet major versions are upgraded by hand.
- **Images:** Trivy scans every image for fixable HIGH and CRITICAL findings before it is pushed. The scan only reports for now, because the current base images have open findings; add `exit-code: 1` to the Trivy steps once they are clean.

## Roadmap

### 1. Kubernetes deployment (in progress)

Done: the three Helm charts in `sandbox-helm-charts`.

Still to do:

- **Environment values** in `sandbox-env-values`: base and `dev` values for the API, web app and Keycloak charts (image tags, public URLs, database secret names).
- **PostgreSQL** in `sandbox-cluster-config`: every namespace (dev, test, perf, prod) gets its own database or schema, for both the API and Keycloak. Only `dev` is created for now. The charts expect the operator-generated secret with `host`, `port`, `dbname`, `user` and `password`.
- **Flux wiring** in `sandbox-cluster-config`: HelmReleases for the three charts, ordered as PostgreSQL ready, then migration Job, then API; namespace, health checks, GHCR pull secret and image automation like the existing apps.
- **Ingress** (Traefik): one host with `/` to the web app and `/api` to the API, a separate host for Keycloak, TLS through cert-manager, and a request body limit that allows model uploads (default 100 MB).
- **Keycloak for dev:** set the public hostname and the web URL so the realm's redirect URIs match the dev host (the realm file only lists `http://localhost:5173`), create the first operator user, and configure SMTP before turning on email verification.
- **API behind http Keycloak:** the API requires an https metadata address outside Development. Either serve Keycloak over https through the ingress or add a setting to relax this for in-cluster addresses.
- **Documentation:** add the new apps to `sandbox-documentation`.
- **Validation** on Minikube in the temporary namespace, then clean up.

### 2. End-to-end test

The web UI has never been run in a browser against real Keycloak and the API. Cover sign-in, registration, operator approval, upload, download and the status changes with a browser test (Playwright), first locally and then on Minikube.

### 3. Known limits

- The model volume is `ReadWriteOnce`, so the API runs as a single replica.
- The migration image is built for `linux-x64`; an arm64 cluster needs a build argument change.
- Keycloak runs as one instance with its own database; no high availability.

### 4. Later

- S3-compatible storage behind `IFileStorage` (Garage, SeaweedFS or a cloud service).
- Printer integration (Moonraker, OctoPrint) and live status updates.
- Creating users from inside the app, so operators need not use the Keycloak console. Prefer a port and a Keycloak Admin API adapter in the existing API (a service account client with `manage-users`) over a separate service; split it out only if identity management has to scale or be isolated.
