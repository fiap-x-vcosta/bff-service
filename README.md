# bff-service

BFF (`bff`) do sistema FIAP X — **única API HTTP pública de produto**. Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

Canon de produto: [`docs`](https://github.com/fiap-x-vcosta/docs) (RNF04, [ADR 002](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/002-progresso-cache-bff.md)). Entrada pública: Gateway do GKE em `api.vcosta-fiap.online` path **`/bff`** ([`infra-k8s`](https://github.com/fiap-x-vcosta/infra-k8s)).

## Escopo

- Agrega `autenticacao`, `upload`, `processamento-api` e `assinatura` via HTTP interno (gateways tipados)
- Redis próprio (compose / Memorystore BASIC) — cache-aside de progresso (TTL default **3s**)
- Rate limit na borda: **Cloud Armor** global + `GCPBackendPolicy` no Service `bff` (exigido pelo Gateway `gke-l7-global-external-managed`); **não** há rate limit no compose local
- **Sem** Cloud SQL; **sem** Pub/Sub; **sem** buckets de mídia
- Smoke GCP via [`e2e`](https://github.com/fiap-x-vcosta/e2e) (`demo-up` / `demo-down`)
- Collection Requestly: [`docs/requestly/bff.requestly.json`](docs/requestly/bff.requestly.json) (var `bffBaseUrl` no env compartilhado do `e2e`)

## PathBase e contrato HTTP

A API usa `UsePathBase("/bff")`. Exemplos:

| Método | Path público | Notas |
|--------|--------------|--------|
| GET | `/bff/health` | Liveness |
| GET | `/bff/meu-plano` | Plano, limites e histórico mensal de uso do usuário (JWT); ver [Meu Plano](#meu-plano) |
| POST | `/bff/auth/registro` | Proxy → `autenticacao` |
| POST | `/bff/auth/login` | Proxy → `autenticacao` |
| GET | `/bff/.well-known/jwks.json` | Proxy → `autenticacao` |
| POST | `/bff/videos` | Sessão de upload (JWT) → `upload`; corpo `nomeOriginal`, `contentType` e `tamanhoBytes`; resposta com `videoId` + URL assinada; **sem** proxy do arquivo ([ADR 006](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/006-upload-url-assinada-finalize.md)) |
| GET | `/bff/videos` | Lista `upload` (`limit`/`cursor`/`sort`/`nome`/`status`) + progresso cache-aside; `prevCursor`/`totalCount`/`totalPages` |
| GET | `/bff/videos/{id}/progresso` | Progresso via Redis/`processamento-api` |
| GET | `/bff/videos/{id}/download` | URL assinada do zip |
| GET | `/bff/videos/{id}/thumbs/{index}` | Proxy thumb |
| POST | `/bff/videos/{id}/cancelamento` | Proxy cancelamento |
| POST | `/bff/videos/{id}/retomada-upload` | Nova URL assinada para envio interrompido; corpo `contentType` e `tamanhoBytes` |

### Meu Plano

`GET /bff/meu-plano` junta os limites e o histórico do `assinatura` ao uso mensal do `upload` ([RF29](https://github.com/fiap-x-vcosta/docs/blob/main/especificacao/02_requisitos-funcionais.md)):

```json
{
  "plano": "padrao",
  "maxVideoMb": 1024,
  "maxUploadMbMes": 20480,
  "meses": [
    { "mes": "2026-02", "plano": "padrao", "maxUploadMbMes": 20480, "bytesEnviados": 52428800 },
    { "mes": "2026-01", "plano": "minimo", "maxUploadMbMes": 2048, "bytesEnviados": 0 }
  ]
}
```

- `meses`: até 12, em UTC, do corrente ao mais antigo, desde a criação da assinatura
- cada mês traz o plano e o volume vigentes ao fim dele
- se `upload` ou `assinatura` falhar, ou o usuário não tiver assinatura: **503**

### CORS (front)

O front (`web`) vive em outro host (`www` / apex). O `bff` habilita CORS só para origens em `Cors:AllowedOrigins` (config / env `Cors__AllowedOrigins__N`).

- **Base / Production (GCP):** `https://www.vcosta-fiap.online`, `https://vcosta-fiap.online` (`appsettings.json` + ConfigMap). **Sem** localhost.
- **Development:** `http://localhost:5173` (Vite), `http://localhost:8087` (compose estático) — só em `appsettings.Development.json` (substitui a lista da base nesse ambiente).

Headers permitidos: `Authorization`, `Content-Type`. Métodos: `GET`, `POST`. Sem cookies (`AllowCredentials` off — JWT no header).

### Timeouts e falha parcial (vigente)

- Timeout HTTP default de progresso/`processamento`: **3s** (`Downstream:Processamento:TimeoutSeconds`).
- `GET /bff/meu-plano`: **5s** por chamada ao `assinatura` (`Downstream:Assinatura:TimeoutSeconds`) e ao uso do `upload`; sem resposta parcial.
- Sessão de upload usa timeout curto (default **30s**); o PUT da mídia vai ao storage, não ao `bff`.
- Na listagem, se Redis/`processamento-api` falhar para um item `extraindo frames`, o item segue na página com **`progresso: null`** (HTTP 200 da lista). Progresso N/total só enriquece `ExtraindoFrames` (em `CriandoZip` a UI usa indicador indeterminado).
- Thumbs na lista são reescritas de `/upload/videos/...` para `/bff/videos/...`.

### Rate limit (GCP)

- **Cloud Armor** (policy `bff-armor`), por IP, `deny(429)` **sem** headers CORS (resposta na borda):
  - **20 req / 60 s:** `/bff/auth/*`, JWKS, `POST /bff/videos`
- **ASP.NET rate limit** (após `UseCors`), por IP, **300 req / 60 s** nas demais rotas — `429` com CORS + Problem Details (debugável no browser)

A policy Armor sobe/desce com `tf-apply` / `tf-destroy` (~US$ 5/policy + regra/mês). **Sempre** destruir na janela (`demo-down`).

## Infra (Terraform)

State: `gs://fiap-x-vcosta-tfstate/bff-service`. Rede/PSA via remote state do [`infra-bootstrap`](https://github.com/fiap-x-vcosta/infra-bootstrap).

| Recurso | Papel |
|---------|--------|
| Memorystore Redis BASIC `bff-redis` | Cache-aside progresso |
| Cloud Armor global `bff-armor` | Rate limit na borda (LB global do Gateway) |
| Secret Manager `bff-service-app-config` | Downstream BaseUrls + Redis host:port |

Apply/destroy **manuais** (`workflow_dispatch`). Sem Cloud SQL.

## Kubernetes

| Objeto | Nome |
|--------|------|
| Deployment / Service / HTTPRoute / HPA / GCPBackendPolicy / HealthCheckPolicy | `bff` |
| ServiceAccount (WI → GSA) | `bff-service` |
| ConfigMap / Secret | `bff` |
| Path público | `/bff` → Service `bff:80` |

## Layout

Clean Architecture: `Domain` ← `Application` ← `Infrastructure` / `Api`. Controllers em `Business/`.

## Local

```bash
cp .env.example .env
# export NUGET_AUTH_TOKEN=…  # PAT read:packages
docker compose up -d redis
dotnet restore bff-service.sln
dotnet run --project src/Api/Api.csproj
curl -fsS http://localhost:8080/bff/health
```

Compose com imagem (profile `app`, porta **8084**):

```bash
export NUGET_AUTH_TOKEN=…
docker compose --profile app up -d --build
curl -fsS http://localhost:8084/bff/health
```

## Testes

```bash
export NUGET_AUTH_TOKEN=… # se necessário
dotnet test tests/UnitTests/UnitTests.csproj -c Release \
  /p:CollectCoverage=true \
  /p:CoverletOutputFormat=cobertura \
  /p:CoverletOutput=../../test-results/coverage/coverage \
  /p:ExcludeByFile=**/Program.cs%2c**/ServiceCollectionExtensions.cs%2c**/WebApplicationExtensions.cs \
  /p:Threshold=80 \
  /p:ThresholdType=line%2Cbranch \
  /p:ThresholdStat=minimum
dotnet test tests/IntegrationTests/IntegrationTests.csproj -c Release
```

## CI / CD

- `ci-dotnet` + `ci-terraform` no PR via [`actions`](https://github.com/fiap-x-vcosta/actions); SonarCloud também no `push` da `main`
- `build-push` em push `main`
- `tf-apply` / `tf-destroy` / `deploy` manuais (`deploy` smoke HTTPS `https://api.vcosta-fiap.online/bff/health`)
