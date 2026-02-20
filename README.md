# Matrix Architect Challenge

Este projeto foi desenvolvido como resposta ao desafio técnico “The Matrix Architect”.  
O objetivo foi construir um ecossistema de microserviços resiliente, lidando com falhas intermitentes, sincronização assíncrona e isolamento de rede.

A proposta não era apenas fazer funcionar, mas estruturar a aplicação de forma organizada e tolerante a falhas.

---

## Arquitetura

```

[Browser]
│
▼
[Next.js :3000]
│
▼
[.NET Middleware :8080]
│
├──▶ [Python Service 1 :8000]  (rede interna)
└──▶ [Python Service 2 :8000]  (rede interna)
│
▼
[Supabase]

````

### Isolamento de Rede

Os serviços Python não possuem portas expostas para o host.

Foi criada uma rede bridge personalizada no Docker, e apenas o container do .NET está exposto para acesso externo.

A comunicação entre os serviços ocorre via DNS interno do Docker, utilizando o nome dos containers como host.

---

## Tecnologias Utilizadas

| Camada | Tecnologia |
|--------|------------|
| Backend | Python 3.11 + FastAPI |
| Middleware | .NET 10 + ASP.NET Core |
| Frontend | Next.js 14 + TypeScript |
| Banco de dados | Supabase (PostgreSQL) |
| Infraestrutura | Docker + Docker Compose |

---

## Funcionalidades

### Backend Python

- Delay aleatório entre 1 e 5 segundos
- 20% das requisições retornam erro (HTTP 503)
- Serviço stateless
- Duas instâncias rodando simultaneamente

---

### Middleware (.NET)

- Implementação manual de Circuit Breaker
- Retry Policy com backoff exponencial (1s, 2s, 4s)
- Load balancing simples (altera entre as instâncias python)
- Validação de hash de integridade
- Salvamento de dados no Supabase apenas quando válidos

O Circuit Breaker abre após 3 falhas consecutivas e fecha automaticamente após 15 segundos.

---

### Frontend (Next.js)

- Dashboard em tempo real
- Implementação de Optimistic UI
- Rollback automático caso o middleware falhe após as tentativas

---

## Estrutura da Tabela no Supabase

```sql
create table processed_jobs (
  id uuid default gen_random_uuid() primary key,
  original text,
  processed_hash text,
  delay_seconds float,
  integrity_hash text,
  created_at timestamp default now()
);
````

---

## Como Executar

### 1. Clone o repositório

```
git clone https://github.com/seu-usuario/matrix-architect-challenge.git
cd matrix-architect-challenge
```

### 2. Configure as variáveis de ambiente

```
cp .env.example .env
```

Preencha no `.env`:

```
SUPABASE_URL=
SUPABASE_KEY=
```

---

### 3. Suba os containers

```
docker compose up --build
```

O Docker aguardará os serviços ficarem `healthy` antes de subir os dependentes.

---

### 4. Acesse

| Serviço                   | URL                                                                          |
| ------------------------- | ---------------------------------------------------------------------------- |
| Frontend                  | [http://localhost:3000](http://localhost:3000)                               |
| Middleware                | [http://localhost:8080/execute](http://localhost:8080/execute)               |
| Status do Circuit Breaker | [http://localhost:8080/execute/status](http://localhost:8080/execute/status) |

---

## Estrutura do Projeto

```
matrix-architect-challenge/
├── docker-compose.yml
├── POSTMORTEM.md
├── backend-python/
├── middleware-dotnet/
└── frontend-nextjs/
```

---

## Comandos Úteis

Ver status dos containers:

```
docker compose ps
```

Logs em tempo real:

```
docker compose logs -f
```

Parar tudo:

```
docker compose down
```

---