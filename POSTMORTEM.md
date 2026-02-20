# Postmortem – Desenvolvimento e decisões do projeto

## Contexto

O objetivo do desafio era construir um ecossistema de microserviços resiliente, com backend instável, middleware com Circuit Breaker e Retry Policy manual, frontend com Optimistic UI e infraestrutura isolada via Docker.

Eu já tinha experiência maior com front e Node, mas aqui precisei trabalhar com .NET e organização de containers em um nível mais arquitetural.

Foi um projeto que me tirou bastante da zona de conforto.

---

## 1. Backend Python – Serviço Instável

A primeira parte foi criar um serviço em FastAPI que simulasse instabilidade real.

Implementei:

- Delay aleatório entre 1 e 5 segundos
- Retorno de erro 503 em aproximadamente 20% das requisições
- Serviço completamente stateless

A parte mais simples foi o código em si.  
O mais importante foi pensar que ele precisava simular comportamento real de falha, porque todo o restante da arquitetura dependia disso.

---

## 2. Middleware em .NET – Parte mais desafiadora

Essa foi a parte onde mais enfrentei dificuldade.

Eu nunca tinha feito algo mais estruturado em .NET antes.  
Precisei estudar durante o desenvolvimento:

- Estrutura de controllers
- Injeção de dependência
- Organização de serviços
- HttpClient dentro de containers
- Estrutura de projeto no padrão ASP.NET Core

Grande parte do tempo foi gasto entendendo como organizar corretamente os serviços dentro da aplicação.

### Circuit Breaker

Implementei manualmente um controle de falhas consecutivas.

A lógica foi:

- Se ocorrerem 3 falhas seguidas, o circuito abre.
- Durante 15 segundos, novas chamadas são bloqueadas.
- Após esse período, o circuito permite novas tentativas.

Implementar manualmente me ajudou a entender como funciona tolerância a falhas além de simplesmente usar biblioteca pronta.

---

### Retry Policy

Implementei tentativas com backoff exponencial:

- 1ª tentativa normal
- 2ª após 1 segundo
- 3ª após 2 segundos
- 4ª após 4 segundos

Isso foi essencial para lidar com as falhas simuladas do backend.

---

### Load Balancer simples

Como havia duas instâncias Python, implementei um round-robin simples alternando entre elas.

Isso garantiu distribuição básica das requisições.

---

### Validação de integridade

Antes de salvar no Supabase, validei um hash de integridade.

Se o hash não for válido, o dado não é persistido.

Isso evita inconsistência mesmo em ambiente instável.

---

## 3. Infraestrutura com Docker – Onde mais tive que pesquisar

A parte de Docker foi onde mais precisei estudar, principalmente como criava os Dockerfiles corretamente.

No início, eu estava expondo as portas dos serviços Python usando `ports`, o que não atendia o requisito do desafio.

Depois de pesquisar melhor, entendi que:

- `ports` expõe para o host
- Containers na mesma rede conseguem se comunicar pelo nome do serviço
- Não é necessário expor portas para comunicação interna

Então:

- Removi `ports` dos serviços Python
- Criei uma rede bridge personalizada
- Mantive apenas o middleware com porta exposta

Depois disso, os serviços Python só podiam ser acessados internamente.

Isso resolveu o problema de isolamento.

---

## 4. Problema de inicialização (o “sufoco” real)

Um dos maiores problemas foi quando tudo parecia certo, mas o middleware não conseguia se conectar ao Python logo na inicialização.

Eu usava `depends_on`, mas descobri que isso só garante que o container iniciou — não que ele está pronto.

Isso gerava erro de conexão nas primeiras requisições.

A solução foi:

- Criar um endpoint `/health` no Python
- Configurar healthcheck no docker-compose
- Usar `condition: service_healthy` no depends_on

Depois disso, o middleware só iniciava quando o Python estivesse realmente pronto.

Essa parte me fez entender melhor como funciona inicialização ordenada em ambiente distribuído.

---

## 5. Frontend com Optimistic UI

No frontend implementei:

- Atualização imediata da interface ao disparar uma ação
- Rollback caso o middleware falhe após as tentativas

Isso melhora a experiência do usuário, mas exige que o backend seja confiável e previsível.

---

## 6. O que eu aprendi com o projeto

Esse projeto exigiu mais arquitetura do que eu estava acostumado.

Aprendi principalmente que:

- Falhas são parte normal de sistemas distribuídos
- Retry sozinho não resolve tudo
- Circuit Breaker evita sobrecarga desnecessária
- Docker networking é mais importante do que parece
- `depends_on` não garante que o serviço está pronto

Também foi meu primeiro contato mais profundo com .NET.  
Precisei estudar bastante durante o desenvolvimento, principalmente documentação oficial, fóruns, vídeos e as famosas IA's :\ .

O tempo foi curto, então precisei priorizar estabilidade e funcionamento correto antes de qualquer refinamento extra.

---