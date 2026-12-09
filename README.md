# bff-service

BFF (`bff`) do sistema FIAP X — **única API HTTP pública de produto**. Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

Canon de produto: [`docs`](https://github.com/fiap-x-vcosta/docs) (RNF04, ADR 002). Entrada pública: Gateway do GKE em `api.vcosta-fiap.online` path **`/bff`** ([`infra-k8s`](https://github.com/fiap-x-vcosta/infra-k8s)).

## Escopo (previsto)

- Agrega `autenticacao`, `upload` e `processamento-api` via HTTP interno
- Redis próprio (compose local / Memorystore no Terraform deste repo) — cache-aside de progresso ([ADR 002](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/002-progresso-cache-bff.md))
- Rate limit na borda: Cloud Armor no Terraform deste serviço (sobe/desce com a demo)
- **Sem** Cloud SQL; **sem** Pub/Sub; **sem** buckets de mídia
- Smoke GCP via [`e2e`](https://github.com/fiap-x-vcosta/e2e) (`demo-up` / `demo-down`)

## Status

Bootstrap do repositório (README, `.cursor`, `AGENTS.md`). Implementação na §12 do checklist de entrega.
