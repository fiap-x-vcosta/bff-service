# Guia para agentes — `bff-service` (FIAP X)

BFF do sistema FIAP X (`bff`). Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

## Antes de mudar código

1. Não inventar requisito fora do [`docs`](https://github.com/fiap-x-vcosta/docs) + decisões já publicadas na org.
2. **Git:** nunca commit/push direto em `main` — branch → PR → merge humano (ver [`.cursor/rules/git-workflow.mdc`](.cursor/rules/git-workflow.mdc)).
3. Naming: proibida a string que combina o produto com “videos” em camel/kebab/snake. Preferir `fiap-x`, `processamento`, `midia`, `frames`, `bff`.
4. README autocontido na org — sem links para material fora do Git da org.
5. Canon de produto: [`fiap-x-vcosta/docs`](https://github.com/fiap-x-vcosta/docs).

## Layout (alvo)

| Peça | Papel |
|------|--------|
| `src/Domain` | Mínimo (sem persistência SQL) |
| `src/Application` | UseCases MediatR + ports (HTTP clients, cache) |
| `src/Infrastructure` | Redis cache-aside, HttpClients |
| `src/Api` | Controllers `Business/`; `UsePathBase("/bff")`; health; Swagger |
| `tests/UnitTests` | Unitários (gate Coverlet 80% line/branch) |
| `tests/IntegrationTests` | HTTP (+ Testcontainers Redis quando couber) |
| `terraform/` | Memorystore BASIC + Cloud Armor + SM app-config; **sem** Cloud SQL |
| `k8s/` | Deployment + Service `bff` + WI + **HTTPRoute** `/bff` + GCPBackendPolicy (Armor) |
| `Dockerfile` | BuildKit + secret `nuget_token` |
| `docker-compose.yml` | API + Redis |
| `docs/requestly/` | Collection **sem** `environments` |
| `.github/workflows/` | `ci-dotnet` + `ci-terraform`; `build-push`; `deploy` / `tf-*` manuais |
| `nuget.config` | `building-blocks` → GitHub Packages (`%NUGET_AUTH_TOKEN%`) |

Dependências apontam para dentro. Sem comentários narrativos em C#. Apply/destroy/deploy GCP só com confirmação humana. Smoke canônico via e2e.

## Regras canônicas (resumo)

- PathBase público `/bff`; rotas de produto (`auth`, `videos`, …) sem prefixo `consultas`
- Progresso: miss Redis → `processamento-api`; falha parcial → `progresso: null`
- Rate limit: Cloud Armor (não middleware na API); local sem Armor
- Account id / KSA / imagem: `bff-service`; Service k8s: `bff`
