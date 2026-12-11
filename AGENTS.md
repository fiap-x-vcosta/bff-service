# Guia para agentes — `bff-service` (FIAP X)

BFF do sistema FIAP X (`bff`). Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

## Antes de mudar código

1. Não inventar requisito fora do [`docs`](https://github.com/fiap-x-vcosta/docs) + decisões já publicadas na org.
2. **Git:** nunca commit/push direto em `main` — branch → PR → merge humano (ver [`.cursor/rules/git-workflow.mdc`](.cursor/rules/git-workflow.mdc)).
3. Naming: proibida a string que combina o produto com “videos” em camel/kebab/snake. Preferir `fiap-x`, `processamento`, `midia`, `frames`, `bff`.
4. README autocontido na org — sem links para material fora do Git da org.
5. Canon de produto: [`fiap-x-vcosta/docs`](https://github.com/fiap-x-vcosta/docs).

## Layout

| Peça | Papel |
|------|--------|
| `src/Domain` | Exceptions de domínio (sem SQL) |
| `src/Application` | Options, ports, ProgressoReader, MediatR (auth proxy + videos) |
| `src/Infrastructure` | Redis/`IDistributedCache`, gateways HTTP tipados |
| `src/Api` | Controllers `Business/` (`auth`, `videos`), PathBase `/bff`, JWT, Problem Details |
| `tests/UnitTests` | Unitários (gate Coverlet 80% line/branch) |
| `tests/IntegrationTests` | HTTP health + 401 JWT sob `/bff` |
| `terraform/` | Memorystore BASIC + Cloud Armor `bff-armor` + SM `bff-service-app-config` |
| `k8s/` | Deployment/Service/`HTTPRoute`/`GCPBackendPolicy`/`HealthCheckPolicy` `bff`; KSA `bff-service` |
| `Dockerfile` | BuildKit + secret `nuget_token` |
| `docker-compose.yml` | Redis + API (profile `app`, porta 8084) |
| `docs/requestly/` | Collection **sem** `environments` |
| `.github/workflows/` | `ci-dotnet` + `ci-terraform`; `build-push`; `deploy` / `tf-*` manuais |
| `nuget.config` | `building-blocks` → GitHub Packages (`%NUGET_AUTH_TOKEN%`) |

Dependências apontam para dentro. Sem comentários narrativos em C#. Apply/destroy/deploy GCP só com confirmação humana. Smoke canônico via e2e.

## Regras canônicas (resumo)

- PathBase público `/bff`; rotas de produto sem prefixo de nome de repo
- Progresso: miss Redis → `processamento-api`; falha parcial → `progresso: null`
- Rate limit: Armor só auth/upload; leituras via rate limiter ASP.NET (429 com CORS); local sem Armor
- Account id / KSA / imagem: `bff-service`; Service k8s: `bff`
- TTL progresso: const default **3s** (`ProgressCacheOptions.DefaultTtlSeconds`)

## Comandos

```bash
export NUGET_AUTH_TOKEN=… # PAT read:packages
dotnet restore bff-service.sln
dotnet build bff-service.sln -c Release
dotnet test tests/UnitTests/UnitTests.csproj -c Release \
  /p:CollectCoverage=true \
  /p:CoverletOutputFormat=cobertura \
  /p:CoverletOutput=../../test-results/coverage/coverage \
  /p:Include=[Domain]*%2c[Application]*%2c[Infrastructure]*%2c[Api]* \
  /p:ExcludeByFile=**/Program.cs%2c**/ServiceCollectionExtensions.cs%2c**/WebApplicationExtensions.cs%2c**/RateLimitingExtensions.cs \
  /p:Threshold=80 \
  /p:ThresholdType=line%2Cbranch \
  /p:ThresholdStat=minimum
dotnet test tests/IntegrationTests/IntegrationTests.csproj -c Release
```
