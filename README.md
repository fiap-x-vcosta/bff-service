# bff-service

BFF (`bff`) do sistema FIAP X — **única API HTTP pública de produto**. Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

Canon de produto: [`docs`](https://github.com/fiap-x-vcosta/docs) (RNF04, [ADR 002](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/002-progresso-cache-bff.md)). Entrada pública: Gateway do GKE em `api.vcosta-fiap.online` path **`/bff`** ([`infra-k8s`](https://github.com/fiap-x-vcosta/infra-k8s)).

## Escopo

- Agrega `autenticacao`, `upload` e `processamento-api` via HTTP interno (gateways tipados)
- Redis próprio (compose / Memorystore na Parte 3) — cache-aside de progresso (TTL default **3s**)
- Rate limit na borda: **Cloud Armor** no Terraform deste serviço (Parte 3); **não** há rate limit no compose local
- **Sem** Cloud SQL; **sem** Pub/Sub; **sem** buckets de mídia
- Smoke GCP via [`e2e`](https://github.com/fiap-x-vcosta/e2e) (`demo-up` / `demo-down`)
- Collection Requestly: [`docs/requestly/bff.requestly.json`](docs/requestly/bff.requestly.json) (var `bffBaseUrl` no env compartilhado do `e2e`)

## PathBase e contrato HTTP

A API usa `UsePathBase("/bff")`. Exemplos:

| Método | Path público | Notas |
|--------|--------------|--------|
| GET | `/bff/health` | Liveness |
| POST | `/bff/auth/registro` | Proxy → `autenticacao` |
| POST | `/bff/auth/login` | Proxy → `autenticacao` |
| GET | `/bff/.well-known/jwks.json` | Proxy → `autenticacao` |
| POST | `/bff/videos` | Proxy upload (JWT) |
| GET | `/bff/videos` | Lista `upload` + progresso cache-aside |
| GET | `/bff/videos/{id}/progresso` | Progresso via Redis/`processamento-api` |
| GET | `/bff/videos/{id}/download` | URL assinada do zip |
| GET | `/bff/videos/{id}/thumbs/{index}` | Proxy thumb |
| POST | `/bff/videos/{id}/cancelamento` | Proxy cancelamento |

### Timeouts e falha parcial (vigente)

- Timeout HTTP default de progresso/`processamento`: **3s** (`Downstream:Processamento:TimeoutSeconds`).
- Upload pode usar timeout maior (default **30s**).
- Na listagem, se Redis/`processamento-api` falhar para um item `processando`, o item segue na página com **`progresso: null`** (HTTP 200 da lista).
- Thumbs na lista são reescritas de `/upload/videos/...` para `/bff/videos/...`.

### Rate limit (GCP)

Cloud Armor (Parte 3), por IP, `deny-429`:

- **5 req / 60 s:** registro, login, JWKS, `POST /bff/videos`
- **60 req / 60 s:** demais rotas sob `/bff`

## Layout

Clean Architecture: `Domain` ← `Application` ← `Infrastructure` / `Api`. Controllers em `Business/` (Parte 2).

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

## CI

- `ci-dotnet` via [`actions`](https://github.com/fiap-x-vcosta/actions) (Sonar key `fiap-x-vcosta_bff-service`)
- Terraform / deploy / HTTPRoute / Armor: Parte 3
