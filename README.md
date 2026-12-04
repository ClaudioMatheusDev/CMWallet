# CMWallet

Aplicação de controle financeiro pessoal: cadastre contas, categorias, transações e metas, e acompanhe o saldo e o resumo do mês. O back-end é uma API REST em **.NET 9** com **Entity Framework Core** e **SQL Server**; o front-end é uma SPA em **Angular 22** com renderização no servidor (SSR).

## Funcionalidades

- **Contas** (conta corrente, poupança e dinheiro) com saldo atual calculado a partir das transações pagas.
- **Categorias** de entrada e de saída.
- **Transações** com filtros por conta, categoria, tipo e período, e paginação.
- **Metas financeiras** com nome, vinculadas a uma conta, com valor alvo, valor já guardado e prazo.
- **Visão geral** do mês: total de entradas e saídas, resultado, valores pendentes e composição por categoria.
- Tema claro e escuro, navegação por teclado e textos em português do Brasil.

## Tecnologias

| Camada | Tecnologias |
| --- | --- |
| API | ASP.NET Core 9, Entity Framework Core 9, SQL Server, OpenAPI + Scalar, Health Checks |
| Front-end | Angular 22 (componentes standalone, signals, sem Zone.js, SSR), TypeScript, CSS próprio com tokens de design |
| Testes | xUnit e NSubstitute (unitários), Testcontainers com SQL Server (integração), Vitest (front-end) |
| Infraestrutura | Docker, Docker Compose, GitHub Actions |

## Arquitetura

A solução segue uma separação em camadas, e as dependências apontam sempre para o domínio:

```text
CMWallet.API              Controllers, middleware de erros, CORS, OpenAPI
   │  ├── CMWallet.Application      Serviços, DTOs, exceções de negócio, interfaces dos repositórios
   │  │        └── CMWallet.Domain       Entidades e enums
   │  └── CMWallet.Infrastructure   DbContext, configurações do EF, migrations, repositórios
   │           ├── CMWallet.Application
   │           └── CMWallet.Domain
CMWallet.Tests            Testes unitários dos serviços (referencia a Application)
CMWallet.IntegrationTests Testes dos repositórios e migrations num SQL Server real (Testcontainers)
frontend/                 SPA Angular
```

A camada `Application` declara as interfaces dos repositórios (`IContaRepository`, `ITransacaoRepository` e outras) e a `Infrastructure` as implementa, então as regras de negócio podem ser testadas sem banco de dados.

### Regras de negócio principais

- **Saldo da conta** = saldo inicial + entradas pagas − saídas pagas. O cálculo roda no banco, em uma subconsulta, sem carregar as transações em memória.
- Uma transação de **entrada** só aceita categoria de entrada, e uma de **saída**, categoria de saída.
- Não pode haver duas **categorias** com o mesmo nome e tipo (sem diferenciar maiúsculas). Um índice único garante o mesmo no banco.
- Não é possível excluir uma **conta** que tenha transações ou metas, nem uma **categoria** usada em transações. O tipo de uma categoria com transações também não pode ser alterado. As chaves estrangeiras usam `Restrict` para garantir o mesmo no banco.
- Em listagens e no resumo, a data final não pode ser anterior à inicial.
- O **resumo** sem datas considera o mês corrente.

### Edições simultâneas

Contas, categorias, transações e metas têm uma coluna `Versao` (`rowversion`). As respostas trazem a `versao` (em base64), e o front-end a devolve no `PUT`. Se o registro tiver mudado desde a leitura, a API responde 409 em vez de sobrescrever a alteração de outra pessoa. A `versao` é opcional no `PUT`: sem ela, a verificação não é feita.

### Tratamento de erros

Todos os erros saem no formato `ProblemDetails` (RFC 9457), com a mensagem pronta para o usuário em `detail`:

| Situação | Status |
| --- | --- |
| Registro não encontrado | 404 |
| Dados inválidos ou regra de negócio violada | 400 |
| Conflito (exclusão com vínculos, tipo imutável, categoria duplicada) | 409 |
| Registro alterado por outra pessoa desde a leitura | 409 |
| Violação de chave estrangeira ou índice único no SQL Server | 409 |
| Erro inesperado (registrado em log) | 500 |

### Datas e fuso horário

Datas de negócio (data da transação, data da meta) usam `DateOnly`. Carimbos de criação e atualização são `DateTime` em UTC e saem da API com o sufixo `Z`. O relógio é injetado via `TimeProvider`, o que torna os testes determinísticos. O "hoje" das regras de negócio (data padrão de uma transação e mês corrente do resumo) usa o fuso configurado em `FusoHorario` (padrão `America/Sao_Paulo`), e não o da máquina: num servidor em UTC, uma transação lançada às 22h no horário de Brasília continua no dia certo. No front-end, as datas trafegam como `yyyy-MM-dd` (veja `core/datas.ts`), porque `toISOString()` converte para UTC e adianta o dia à noite no Brasil.

## Como executar

### Com Docker (mais rápido)

Com o [Docker](https://www.docker.com/) instalado, na raiz do repositório:

```bash
docker compose up --build
```

Isso sobe o SQL Server, a API (que cria o banco e aplica as migrations) e o front-end. Acesse `http://localhost:4200`; a API também fica exposta em `http://localhost:5161`. A senha padrão do SQL Server serve só para uso local: para trocá-la, copie `.env.example` para `.env` e ajuste `MSSQL_SA_PASSWORD`.

### Sem Docker

#### Pré-requisitos

- [.NET SDK 9](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) 22 ou superior, com npm (o Angular 22 não roda no Node 20)
- SQL Server (por exemplo, o LocalDB que acompanha o Visual Studio)

#### 1. Banco de dados

A connection string de desenvolvimento está em `CMWallet.API/appsettings.Development.json` e aponta para uma instância LocalDB chamada `MinhaInstancia`. Ajuste para o seu ambiente, por exemplo `(localdb)\MSSQLLocalDB`.

Para não versionar credenciais, prefira o user-secrets:

```bash
cd CMWallet.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=...;Database=CMWallet;..."
```

Em desenvolvimento, a API cria o banco e aplica as migrations ao iniciar (`Database:AplicarMigrationsAoIniciar`). Em outros ambientes, essa opção vem desligada; aplique as migrations manualmente:

```bash
dotnet tool restore
dotnet ef database update --project CMWallet.Infrastructure --startup-project CMWallet.API
```

#### 2. API

```bash
dotnet run --project CMWallet.API
```

A API sobe em `http://localhost:5161`. Em desenvolvimento, a documentação interativa (Scalar) fica em `/scalar/v1` e o health check em `/health`. O arquivo `CMWallet.API/CMWallet.API.http` traz requisições de exemplo para cada recurso.

#### 3. Front-end

```bash
cd frontend
npm install
npm start
```

Acesse `http://localhost:4200`. O `ng serve` encaminha `/api` para a API (veja `frontend/proxy.conf.json`), então não é preciso configurar CORS no desenvolvimento.

### Front-end em produção

`npm run build` gera os arquivos do navegador e um servidor Node (Express). Para executá-lo:

```bash
cd frontend
API_URL=http://localhost:5161 NG_ALLOWED_HOSTS=localhost npm run serve:ssr:frontend
```

O servidor responde na porta `PORT` (padrão 4000), serve os arquivos estáticos e encaminha `/api` para o endereço em `API_URL` (veja `src/api-proxy.ts`), então o navegador fala com uma única origem. `NG_ALLOWED_HOSTS` lista os domínios aceitos, separados por vírgula: é a proteção do Angular contra SSRF, e um host fora da lista recebe 400. As páginas são renderizadas no navegador (`RenderMode.Client`), porque mostram dados do usuário e não precisam de SEO.

### Primeiros passos no app

Cadastre uma **conta** e ao menos uma **categoria** de entrada e uma de saída. Com isso já é possível lançar transações e ver a visão geral do mês.

### Testes

```bash
dotnet test CMWallet.Tests                # back-end, unitários
dotnet test CMWallet.IntegrationTests     # back-end, integração (requer Docker)
cd frontend && npm test                   # front-end (Vitest)
```

Os testes de integração sobem um SQL Server em container e rodam as migrations de verdade. Eles cobrem o cálculo do saldo, o agrupamento do resumo, os filtros e a paginação, as restrições do banco, o controle de edições simultâneas e a migração de dados existentes.

A cada push e pull request, o GitHub Actions (`.github/workflows/ci.yml`) roda os testes do back-end e do front-end, o build de produção e o build das imagens Docker.

## Endpoints

| Recurso | Rota base | Operações |
| --- | --- | --- |
| Contas | `/api/contas` | `GET` (lista e por id), `POST`, `PUT`, `DELETE` |
| Categorias | `/api/categorias` | `GET` (lista e por id), `POST`, `PUT`, `DELETE` |
| Transações | `/api/transacoes` | `GET` (lista paginada e por id), `POST`, `PUT`, `DELETE` |
| Metas | `/api/metas` | `GET` (lista e por id), `POST`, `PUT`, `DELETE` |
| Resumo | `/api/resumo` | `GET` com `dataInicio`, `dataFim` e `contaId` opcionais |

Exemplo de listagem filtrada: `GET /api/transacoes?contaId=1&dataInicio=2026-10-01&dataFim=2026-10-31&pagina=1&tamanhoPagina=20`. O tamanho máximo de página é 100.

## Estrutura do repositório

```text
CMWallet.API/              Controllers por recurso, Program.cs, middleware
CMWallet.Application/      Dtos, Services, Interfaces, Exceptions
CMWallet.Domain/           Entities, Enums
CMWallet.Infrastructure/   Persistence (DbContext e Configurations), Repositories, Migrations
CMWallet.Tests/            Testes unitários dos serviços
CMWallet.IntegrationTests/ Testes de integração com SQL Server
frontend/                  Angular (core, shared, features, styles)
```

## Próximos passos

- Autenticação e vínculo dos dados a cada usuário
- Transferências entre contas e lançamentos recorrentes

