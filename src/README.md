# 后端架构与开发人员指南

第一次接手项目，建议先跑通 **Agent.Api 的智能体列表**。这是当前贯通 HTTP、授权范围、应用服务、领域仓储和 PostgreSQL 的业务用例。只查看启动和匿名响应，无需数据库、模型服务、消息队列或课程平台。

[快速启动](#快速启动) · [架构与分层](#架构与分层) · [请求跟踪](#请求跟踪) · [数据库与迁移](#数据库与迁移) · [日常开发](#日常开发) · [文件索引](#文件索引)

本文按仓库当前代码说明。后续 Runtime、ModelGateway、知识库和开放渠道的目标见[分阶段实施方案](../docs/01-技术选型与实施方案.md)。数据库全量设计见[数据结构设计](../docs/02-PostgreSQL数据结构设计.md)，当前 EF 迁移只建智能体主表及索引。

## 快速启动

以下 PowerShell 命令均从**仓库根目录**执行，当前目录下应能看到 `src`、`tests` 和 `global.json`。如果已经在 `src`，先运行 `Set-Location ..`。

### 1. 构建并启动管理端

安装稳定版 .NET 10 SDK。首次还原需要可用的 NuGet 源或本地缓存。Visual Studio 可直接打开 [Backend.sln](Backend.sln)，选择 `Agent.Api` 为启动项目。

```powershell
dotnet --version
dotnet restore ./src/Backend.sln
dotnet build ./src/Backend.sln --no-restore
dotnet run --project ./src/AgentPlatform/Agent.Api --no-build
```

### 2. 在第二个终端验证

```powershell
$base = "http://localhost:5091"
Invoke-RestMethod "$base/health/live"
Invoke-RestMethod "$base/api/v1/agents" -Headers @{ "X-Request-Id" = "guide-001" } |
    ConvertTo-Json -Depth 5
curl.exe -i "$base/health/ready"
```

未接入正式认证时，列表请求的预期响应如下。

```json
{
  "code": 0,
  "message": "success",
  "data": [],
  "requestId": "guide-001"
}
```

| 现象 | 如何判断 |
|---|---|
| `/health/live` 返回 200 | 进程可以响应 HTTP。此探针不访问数据库。 |
| `/health/ready` 返回 503 | 未配置连接时符合预期。已配置时检查目标库、迁移、表名和读取权限。主表可读后应返回 200。 |
| 列表返回 200 和空数组 | 无有效授权范围时会跳过查询。即使就绪检查通过，也可能没有可见记录。用下文的数据库集成测试验证有数据的路径。 |
| 无法连接 | 核对控制台实际监听地址和端口。启动配置仅用于本地开发，禁用启动配置后端口可能不同。 |

### 3. 按需启动其他宿主

每条启动命令单独占用一个终端，按 Ctrl+C 停止。表中路径接在 `dotnet run --project` 后。

| 项目路径 | 默认地址 | 当前能力与限制 |
|---|---|---|
| `./src/AgentPlatform/Agent.Api` | http://localhost:5091 | 管理端、列表及探针。工作流列表固定为空，平台信息中的模块名表示规划范围。 |
| `./src/AgentPlatform/Agent.Worker` | 无 HTTP 端口 | 只执行启停生命周期，暂不领取任务。 |
| `./src/AgentPlatform/VectorService.Api` | http://localhost:5093 | 仅供本机联调。尚无服务认证和租户隔离，重启清空内存索引。勿对外暴露或写入真实数据。 |
| `./src/CoursePlatform/Course.Api` | http://localhost:5092 | 课程平台暂缓，保留存活检查、平台信息和空列表。 |
| `./src/CoursePlatform/Course.Worker` | 无 HTTP 端口 | 独立启停的课程后台进程。 |

## 架构与分层

**宿主决定进程如何运行，模块决定业务由谁负责，程序集限制代码可以依赖谁。** 本项目使用原生 .NET 依赖注入，借鉴 ABP 的模块组织方式。五个程序集共同实现一个 Agents 模块，随管理宿主部署。Worker、向量服务和课程平台各有独立入口。

```mermaid
flowchart TB
    Host["Agent.Api · 依赖注入与路由"]
    Host -.装配.-> Web["Agents.HttpApi"]
    Host -.注册.-> App["Agents.Application"]
    Host -.注册.-> EF["Agents.EntityFrameworkCore"]
    Host -.选择.-> PG["Agents.Migrations.PostgreSql"]
    Web --> Contracts["Agents.Application.Contracts"]
    App --> Contracts
    App --> Domain["Agents.Domain"]
    EF --> Domain
    EF --> Infra["Database.EntityFrameworkCore"]
    PG --> EF
    PG --> Provider["Database.PostgreSql"]
    Provider --> Infra
    Infra --> Opt["Database.Abstractions"]
    Web --> Shared["BuildingBlocks.AspNetCore"]
```

实线从引用方指向被引用的程序集，虚线表示宿主装配。图中省略部分宿主引用。执行期间，DI 将接口解析为具体对象，因此应用服务可以使用仓储，而无需引用 EF 实现。

| 层 | 开发时放什么 | 边界 |
|---|---|---|
| HttpApi | 路由、输入绑定、HTTP 响应 | 通过应用契约调用，不操作仓储或 DbContext |
| Application.Contracts | 服务接口、DTO、读取范围 | 可供其他模块引用，禁止暴露领域实体、EF 类型和 HttpContext |
| Application | 权限检查、用例编排、结果映射 | 依赖仓储接口。新增写操作时由用例界定事务范围 |
| Domain | 实体、业务不变量、仓储接口 | 不依赖 HTTP、EF 或具体模型厂商 |
| EntityFrameworkCore | 通用映射、仓储实现、上下文、存储健康检查 | 数据库专用语法交给提供程序及迁移包 |

**共享代码如何归类**

- 多个平台都能使用的主体、审计、消息契约放在 `BuildingBlocks.Core`。HTTP 响应、中间件和探针类型放在 `BuildingBlocks.AspNetCore`。两者当前独立。旧的 `AgentPlatform.BuildingBlocks.Api` 与 `Diagnostics` 命名空间已迁入 `BuildingBlocks.AspNetCore` 对应子命名空间。
- 向量服务请求与响应归 `VectorService.Contracts`。调用方通过内部 HTTP 访问服务，存储接口和实现仅属于 `VectorService.Api`。
- 数据库配置与驱动适配归 `Database.*`。每个模块管理自己的上下文和表，其他模块经应用契约访问。未来独立部署时，先验证远程适配器与本地实现的契约一致性，再迁移模块数据和切换调用。

## 请求跟踪

按下图顺序调试 `GET /api/v1/agents`。建议先在 [AgentEndpoints](AgentPlatform/Modules/Agents/Agents.HttpApi/Endpoints/AgentEndpoints.cs) 和 [AgentAppService](AgentPlatform/Modules/Agents/Agents.Application/AgentAppService.cs) 设置断点。

```mermaid
sequenceDiagram
    actor Client as 调用方
    participant API as Agent.Api 与 HttpApi
    participant App as AgentAppService
    participant Access as AgentReadAccess
    participant Repo as AgentRepository
    participant DB as PostgreSQL
    Client->>API: GET /api/v1/agents
    API->>App: IAgentAppService.ListAsync
    App->>Access: 读取 Current
    Access-->>App: 工作空间与所有者，或空
    alt 缺少有效范围
        App-->>API: 空列表，不访问业务表
    else 范围有效
        App->>Repo: ListOwnedAsync
        Repo->>DB: 按工作空间、所有者和删除状态过滤
        DB-->>Repo: 按编码排序的记录
        Repo-->>App: 只读领域对象集合
        App-->>API: AgentDto 列表
    end
    API-->>Client: ApiResponse 与 requestId
```

1. 宿主把 `/api/v1` 和模块端点 `/agents` 组合起来。中间件沿用非空 `X-Request-Id` 或使用宿主跟踪标识。它只用于关联请求，不代表身份或幂等键。
2. [AgentReadAccess](AgentPlatform/Agent.Api/AgentReadAccess.cs) 要求同一已认证身份提供 `ClaimTypes.NameIdentifier`、`workspace_id` 和 `permission=agents.read.own`。前两项必须能解析成非空 GUID。正式 CAS 尚未接入，直接添加工作空间请求头不会获得权限。
3. [AgentRepository](AgentPlatform/Modules/Agents/Agents.EntityFrameworkCore/Repositories/AgentRepository.cs) 将三个筛选条件放入数据库查询。应用层只返回 `id`、`code`、`name` 和 `status`。取消信号从 HTTP 传至 EF 查询。

### 内部向量接口

路由前缀为 `/internal/vector/v1`。使用 [VectorContracts.cs](AgentPlatform/VectorService.Contracts/VectorContracts.cs) 查看请求和响应中每个字段的含义。

| 方法与相对路径 | 输入及结果 |
|---|---|
| `POST /indexes` | 提交索引编码、归属、维度与模型信息。内存实现对同编码复用首次配置。 |
| `GET /indexes/{indexCode}` | 查询描述，未找到返回 HTTP 404 和业务码 40401。 |
| `POST /indexes/{indexCode}/vectors:upsert` | 按向量标识覆盖或新增，返回提交条数。逐条处理，遇到维度错误时前面的写入可能已生效。 |
| `POST /indexes/{indexCode}/vectors:query` | 按元数据过滤，计算余弦相似度，按分数降序返回。当前 TopK 限定在 1～100。 |
| `POST /indexes/{indexCode}/vectors:delete` | 提交 `vectorIds`，返回实际删除数量。 |

## 数据库与迁移

### 如何配置

当前仅注册 PostgreSQL，按 PostgreSQL 18 验证。宿主在启动时读取 [appsettings.json](AgentPlatform/Agent.Api/appsettings.json) 及环境变量，修改后重启。除 Schema 外，配置逐项按模块覆盖、平台默认、代码兼容默认值解析。

| 配置 | 默认值 | 作用 |
|---|---|---|
| `Database:Default:Provider` | `PostgreSql` | 从宿主显式注册的提供程序中选择。未知名称导致启动失败。 |
| `Database:Default:ConnectionStringName` | `AgentPlatform` | 指向 `ConnectionStrings` 中的键。通过密钥管理注入 `ConnectionStrings__AgentPlatform`。 |
| `Database:Default:CommandTimeout` | `30` | 单条数据库命令的超时秒数，必须为正整数。 |
| `Database:Modules:Agents:Schema` | `agent` | 必须与迁移包一致。任意更改会导致启动校验失败。 |

例如，以下配置让 Agents 改用独立连接，保留默认驱动。在启动宿主的终端中设置，并由环境提供 `ConnectionStrings__AgentsDb`。缺少该连接时不会回退到默认库。

```powershell
$env:Database__Modules__Agents__ConnectionStringName = "AgentsDb"
$env:Database__Modules__Agents__CommandTimeout = "45"
```

运行账号需要目标库的连接权限、`agent` 模式的 USAGE 和 `agent.agent_info` 的 SELECT。迁移账号单独管理。**宿主启动不自动建表，也不会迁移存量数据。**

### 生成并检查 SQL

从仓库根目录执行。先确认 `dotnet ef --version` 为 10.x。若机器已有其他主版本，可将工具安装到独立目录，仅在当前终端优先使用该目录。

```powershell
# 已有 dotnet-ef 10.x 时跳过这三行
$efTools = Join-Path $env:TEMP "agent-platform-ef10"
dotnet tool install dotnet-ef --version 10.0.8 --tool-path $efTools
$env:PATH = "$efTools;$env:PATH"

dotnet ef --version
$migrations = "./src/Migrations/PostgreSql/Agents.Migrations.PostgreSql"
$startup = "./src/AgentPlatform/Agent.Api"
$sql = Join-Path $env:TEMP "agents-migrations.sql"
dotnet ef migrations script --idempotent --project $migrations --startup-project $startup --output $sql
Get-Content $sql
```

1. 确认脚本目标为 `agent`，初始迁移编号为 `20261216142245_InitialAgents`，迁移历史表为 `agent."__EFMigrationsHistory"`。
2. 在空开发库中由迁移账号执行审核后的脚本，再配置运行账号权限。若已有历史 SQL 建立的表却缺少 EF 历史记录，先比对基线并编制增量迁移。幂等脚本依赖迁移历史，无法自动识别手工建表。
3. 启动管理端，确认 `/health/ready` 返回 200。若连接正常但仍返回 503，核对目标库、表、映射列和读取权限。

修改实体结构时先改通用映射，厂商专有规则放入 `AgentsPostgreSqlProvider`。在上面同一终端执行 `dotnet ef migrations add 变更名称 --project $migrations --startup-project $startup`，将“变更名称”替换为本次变更的英文名称。检查 Up、Down、设计器与快照，再生成 SQL。不要改写已部署的迁移。

### 如何增加数据库适配

新增引擎时，实现 `IDatabaseProvider<TContext>`，为目标模块建立独立迁移项目、快照和历史表，再在宿主注册。验证驱动、类型映射、唯一约束、并发和数据回切后才能切换。达梦、人大金仓等目前仍是候选，详见[实施方案第 2.4 节](../docs/01-技术选型与实施方案.md)。

## 日常开发

### 示例：给智能体列表增加按名称筛选

这是开发演练，当前接口尚未提供该参数。

1. **约定输入。** 在 `Agents.Application.Contracts` 定义筛选条件，明确空白值、长度和匹配规则。范围信息继续由 `IAgentReadAccess` 提供。
2. **接收请求。** 在 `AgentEndpoints` 绑定查询参数并执行格式校验。保持现有响应封装和取消信号传递。
3. **编排用例。** 在 `AgentAppService` 检查读取范围，规范化筛选值，再传给 `IAgentRepository`。同步修改领域接口与 EF 实现。
4. **验证查询。** 在 `AgentRepository` 现有工作空间、所有者和软删除条件上追加筛选，保留稳定排序。在真实数据库验证中文名称、空值和同名跨空间记录。
5. **检查影响。** 不传参数时应与旧结果一致。若只查询现有列且模型未变，无需新增迁移。修改接口后同步更新测试和本指南。

### 新增业务模块

以 `AgentPlatform/Modules/Agents/` 为模板，一个业务模块一个目录。按真实用例创建项目，先明确契约和数据归属，再实现领域、应用、持久化和 HTTP 入口。无 HTTP 入口时无需建立空的 HttpApi。将新项目加入 `src/Backend.sln`，在对应宿主注册服务和端点，并增加依赖边界测试。

- 跨模块只引用对方的 Application.Contracts。禁止跨模块使用仓储、导航属性、直接联表或共享写事务。
- 新增写操作时，明确并发版本、幂等条件和审计。需要发布事件时，业务变更与本模块 Outbox 在同一事务提交。当前公共库仅提供相关契约。
- 遵守[架构规则](../.cursor/rules/10-architecture.mdc)、[后端规范](../.cursor/rules/20-backend-dotnet.mdc)和[中文注释规范](../.cursor/rules/05-comments.mdc)。公开成员缺少 XML 文档会导致构建失败。私有成员、位置记录参数、路由和 SQL 也要补充说明。

### 测试与提交前检查

```powershell
dotnet build ./src/Backend.sln
dotnet test ./src/Backend.sln --no-build
git diff --check
```

**数据库测试会执行迁移并写入临时记录。** 仅将 `AGENTS_TEST_DATABASE` 指向隔离的 PostgreSQL 测试库，配置后重跑测试。未配置时数据库用例会跳过。可单独运行以下用例，确认其结果显示为通过。

```powershell
dotnet test ./src/Backend.sln --no-build --filter "FullyQualifiedName~MigratedDatabaseFiltersWorkspaceOwnerAndDeletedRows"
```

测试宿主通过 `TestAccess` 注入授权范围，覆盖实际 HTTP 端点与数据库查询。正式身份认证、生产向量引擎、Worker 调度尚未在这组测试中验证。

## 文件索引

下列路径相对 `src/`。按项目分组，点击文件名即可打开源码。包含解决方案、工程文件、配置、迁移和仓库根目录的测试项目，省略 `bin/`、`obj/` 等本地生成内容。

### 解决方案和构建

| 文件 | 职责与维护提示 |
|---|---|
| [Backend.sln](Backend.sln) | 解决方案入口，组织五个宿主、类库和仓库根目录下的测试项目。 |
| [Directory.Build.props](Directory.Build.props) | 统一 src 下项目的 net10.0、可空检查、预览语言版本、警告即错误、固定全球化模式和 XML 文档生成。 |
| [README.md](README.md) | 本指南。新增项目、接口、迁移或启动参数时同步更新。 |

### 管理端和后台宿主

**`AgentPlatform/Agent.Api/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Agent.Api.csproj](AgentPlatform/Agent.Api/Agent.Api.csproj) | 管理端 Web 宿主。引用模块服务、HTTP 层、持久化层和 PostgreSQL 迁移包，供启动时组装实现。 |
| [Program.cs](AgentPlatform/Agent.Api/Program.cs) | 启动入口。注册依赖与就绪检查，启用请求追踪和异常处理，挂载 /api/v1 路由组。 |
| [AgentReadAccess.cs](AgentPlatform/Agent.Api/AgentReadAccess.cs) | 从已认证身份读取 NameIdentifier、workspace_id 和 agents.read.own 权限，缺少条件时不授予读取范围。 |
| [appsettings.json](AgentPlatform/Agent.Api/appsettings.json) | 平台默认数据库、Agents 的 Schema、主机名和日志级别。连接凭据从环境注入。 |
| [Properties/launchSettings.json](AgentPlatform/Agent.Api/Properties/launchSettings.json) | 本地 Agent.Api 启动配置，使用 Development 环境和 5091 端口。 |

**`AgentPlatform/Agent.Worker/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Agent.Worker.csproj](AgentPlatform/Agent.Worker/Agent.Worker.csproj) | 使用 Microsoft.Extensions.Hosting 的独立可执行项目，无 Web 运行时引用。 |
| [Program.cs](AgentPlatform/Agent.Worker/Program.cs) | 注册 AgentWorker，记录启动和停止日志。目前只等待取消信号，没有任务领取逻辑。 |

### Agents 五层模块

**`AgentPlatform/Modules/Agents/Agents.HttpApi/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Agents.HttpApi.csproj](AgentPlatform/Modules/Agents/Agents.HttpApi/Agents.HttpApi.csproj) | 仅引用本模块应用契约、公共 Web 组件与 ASP.NET Core 框架。 |
| [Endpoints/AgentEndpoints.cs](AgentPlatform/Modules/Agents/Agents.HttpApi/Endpoints/AgentEndpoints.cs) | 注册名为 ListAgents 的 GET /agents，传递取消信号并封装响应。完整路径由宿主组装。 |

**`AgentPlatform/Modules/Agents/Agents.Application.Contracts/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Agents.Application.Contracts.csproj](AgentPlatform/Modules/Agents/Agents.Application.Contracts/Agents.Application.Contracts.csproj) | 面向 HTTP 层和其他模块的纯契约程序集，不引用领域、EF 或 Web。 |
| [IAgentAppService.cs](AgentPlatform/Modules/Agents/Agents.Application.Contracts/IAgentAppService.cs) | 定义 IAgentAppService、AgentDto、IAgentReadAccess 和 AgentReadScope，约定列表输出和可见范围。 |

**`AgentPlatform/Modules/Agents/Agents.Application/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Agents.Application.csproj](AgentPlatform/Modules/Agents/Agents.Application/Agents.Application.csproj) | 引用本模块契约、领域和 DI 抽象。用例不直接依赖具体存储。 |
| [AgentAppService.cs](AgentPlatform/Modules/Agents/Agents.Application/AgentAppService.cs) | 实现 ListAsync，先检查读取范围，再调用仓储并映射 DTO。同文件的 AddAgentsApplication 注册作用域服务。 |

**`AgentPlatform/Modules/Agents/Agents.Domain/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Agents.Domain.csproj](AgentPlatform/Modules/Agents/Agents.Domain/Agents.Domain.csproj) | 独立领域程序集，不依赖 Web、数据库驱动或应用服务。 |
| [Agent.cs](AgentPlatform/Modules/Agents/Agents.Domain/Agent.cs) | 智能体主记录，含工作空间、所有者、状态、行版本和软删除时间。当前只支持持久化还原和读取。 |
| [Repositories/IAgentRepository.cs](AgentPlatform/Modules/Agents/Agents.Domain/Repositories/IAgentRepository.cs) | 定义按工作空间和所有者查询的仓储接口，返回领域对象集合。 |

**`AgentPlatform/Modules/Agents/Agents.EntityFrameworkCore/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Agents.EntityFrameworkCore.csproj](AgentPlatform/Modules/Agents/Agents.EntityFrameworkCore/Agents.EntityFrameworkCore.csproj) | 引用领域、通用数据库适配接口、EF 关系库和健康检查抽象，不直接依赖 Npgsql。 |
| [AgentsDbContext.cs](AgentPlatform/Modules/Agents/Agents.EntityFrameworkCore/AgentsDbContext.cs) | 提供 Agents 实体集。先应用模块通用映射，再交给已选提供程序补充专用映射。 |
| [Configurations/AgentConfiguration.cs](AgentPlatform/Modules/Agents/Agents.EntityFrameworkCore/Configurations/AgentConfiguration.cs) | 定义 agent_info 表名、列名、长度、主键与并发标记。行版本递增逻辑尚未实现。 |
| [Repositories/AgentRepository.cs](AgentPlatform/Modules/Agents/Agents.EntityFrameworkCore/Repositories/AgentRepository.cs) | 无跟踪读取。强制匹配工作空间、所有者及未删除条件，按编码升序返回。 |
| [AgentsStorageCheck.cs](AgentPlatform/Modules/Agents/Agents.EntityFrameworkCore/AgentsStorageCheck.cs) | 验证连接配置并发起零行查询，检查主表、映射列和读取权限。 |
| [DependencyInjection.cs](AgentPlatform/Modules/Agents/Agents.EntityFrameworkCore/DependencyInjection.cs) | AddAgentsPersistence 将 Agents 交给通用注册器，并绑定 IAgentRepository 实现。 |

### 公共组件

**`BuildingBlocks/BuildingBlocks.Core/`**

| 文件 | 职责与维护提示 |
|---|---|
| [BuildingBlocks.Core.csproj](BuildingBlocks/BuildingBlocks.Core/BuildingBlocks.Core.csproj) | 无项目或包引用的公共契约库。此处只放可跨平台复用的类型。 |
| [Security/ActorContext.cs](BuildingBlocks/BuildingBlocks.Core/Security/ActorContext.cs) | 定义操作主体、访问器和匿名实现。当前 Agents 列表使用自己的读取范围契约。 |
| [Audit/AuditContracts.cs](BuildingBlocks/BuildingBlocks.Core/Audit/AuditContracts.cs) | 定义 AuditEvent 和 IAuditWriter，约定资源操作及脱敏详情的写入方式。 |
| [Messaging/OutboxContracts.cs](BuildingBlocks/BuildingBlocks.Core/Messaging/OutboxContracts.cs) | 定义 OutboxMessage 和 IOutboxWriter，尚未提供投递进程或数据库实现。 |

**`BuildingBlocks/BuildingBlocks.AspNetCore/`**

| 文件 | 职责与维护提示 |
|---|---|
| [BuildingBlocks.AspNetCore.csproj](BuildingBlocks/BuildingBlocks.AspNetCore/BuildingBlocks.AspNetCore.csproj) | 仅为 Web 宿主及 HTTP 层提供共享能力，引用 ASP.NET Core 运行时。 |
| [Api/ApiResponse.cs](BuildingBlocks/BuildingBlocks.AspNetCore/Api/ApiResponse.cs) | 统一响应 ApiResponse<T>、错误信息 ErrorData 和成功、失败工厂方法。 |
| [Api/RequestIdMiddleware.cs](BuildingBlocks/BuildingBlocks.AspNetCore/Api/RequestIdMiddleware.cs) | 读取或生成 X-Request-Id，保存在请求上下文并写回响应头。 |
| [Diagnostics/HealthStatus.cs](BuildingBlocks/BuildingBlocks.AspNetCore/Diagnostics/HealthStatus.cs) | 定义存活响应的服务名、状态、UTC 时间和版本。 |

### 数据库与迁移包

**`Database/Database.Abstractions/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Database.Abstractions.csproj](Database/Database.Abstractions/Database.Abstractions.csproj) | 数据库配置抽象库，仅依赖配置接口。 |
| [DatabaseOptions.cs](Database/Database.Abstractions/DatabaseOptions.cs) | 按字段解析模块配置、平台默认值和兼容默认值，校验非空字段与命令超时。 |

**`Database/Database.EntityFrameworkCore/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Database.EntityFrameworkCore.csproj](Database/Database.EntityFrameworkCore/Database.EntityFrameworkCore.csproj) | 依赖数据库配置抽象与 EF 关系库，供持久化模块复用。 |
| [IDatabaseProvider.cs](Database/Database.EntityFrameworkCore/IDatabaseProvider.cs) | 定义提供程序名称、校验、上下文配置与模型映射四项职责。 |
| [DependencyInjection.cs](Database/Database.EntityFrameworkCore/DependencyInjection.cs) | AddPlatformDbContext 按名称选择唯一提供程序，验证配置并固定启动时的连接。 |

**`Database/Database.PostgreSql/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Database.PostgreSql.csproj](Database/Database.PostgreSql/Database.PostgreSql.csproj) | 引入 Npgsql 驱动，隔离 PostgreSQL 专属依赖。 |
| [PostgreSqlProvider.cs](Database/Database.PostgreSql/PostgreSqlProvider.cs) | 配置驱动、命令超时、迁移程序集、历史表与默认 Schema，留出模块映射扩展点。 |

**`Migrations/PostgreSql/Agents.Migrations.PostgreSql/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Agents.Migrations.PostgreSql.csproj](Migrations/PostgreSql/Agents.Migrations.PostgreSql/Agents.Migrations.PostgreSql.csproj) | 组合通用 PostgreSQL 驱动和 Agents 持久化层，独立管理迁移链。 |
| [AgentsPostgreSqlProvider.cs](Migrations/PostgreSql/Agents.Migrations.PostgreSql/AgentsPostgreSqlProvider.cs) | 指定 agent 模式、数据库时间默认值和仅覆盖未删除记录的唯一及查询索引。 |
| [Migrations/20261216142245_InitialAgents.cs](Migrations/PostgreSql/Agents.Migrations.PostgreSql/Migrations/20261216142245_InitialAgents.cs) | 初始迁移。Up 创建主表和索引，Down 会删表，回退前必须评估数据损失。 |
| [Migrations/20261216142245_InitialAgents.Designer.cs](Migrations/PostgreSql/Agents.Migrations.PostgreSql/Migrations/20261216142245_InitialAgents.Designer.cs) | EF 生成的本次迁移目标模型，保留用于还原历史结构。 |
| [Migrations/AgentsDbContextModelSnapshot.cs](Migrations/PostgreSql/Agents.Migrations.PostgreSql/Migrations/AgentsDbContextModelSnapshot.cs) | EF 生成的最近模型基线，后续迁移以此计算差异，随迁移一起提交。 |

### 向量服务

**`AgentPlatform/VectorService.Contracts/`**

| 文件 | 职责与维护提示 |
|---|---|
| [VectorService.Contracts.csproj](AgentPlatform/VectorService.Contracts/VectorService.Contracts.csproj) | 独立 DTO 程序集，调用者可只引用此项目，无需引用服务宿主。 |
| [VectorContracts.cs](AgentPlatform/VectorService.Contracts/VectorContracts.cs) | 逻辑索引、批量写入、检索命中及删除的请求和响应类型。修改时核对调用方兼容性。 |

**`AgentPlatform/VectorService.Api/`**

| 文件 | 职责与维护提示 |
|---|---|
| [VectorService.Api.csproj](AgentPlatform/VectorService.Api/VectorService.Api.csproj) | 独立向量 Web 宿主，引用公共 Web 层和向量契约。 |
| [Program.cs](AgentPlatform/VectorService.Api/Program.cs) | 注册单例内存适配器，映射健康探针及内部向量 API。 |
| [IVectorStoreAdapter.cs](AgentPlatform/VectorService.Api/IVectorStoreAdapter.cs) | 存储适配器接口，定义建索引、读取、写入、检索、删除。接入新引擎从这里开始。 |
| [InMemoryVectorStore.cs](AgentPlatform/VectorService.Api/InMemoryVectorStore.cs) | 进程内字典存储，逐条检查维度，按元数据过滤并计算余弦相似度，TopK 限制在 1～100。 |
| [appsettings.json](AgentPlatform/VectorService.Api/appsettings.json) | 向量服务标识、日志和主机名设置。没有生产向量库连接。 |
| [Properties/launchSettings.json](AgentPlatform/VectorService.Api/Properties/launchSettings.json) | 本地向量服务的启动配置，监听 5093。 |

### 课程平台

**`CoursePlatform/Course.Api/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Course.Api.csproj](CoursePlatform/Course.Api/Course.Api.csproj) | 课程 Web 宿主只引用公共 Web 组件，保持独立运行。 |
| [Program.cs](CoursePlatform/Course.Api/Program.cs) | 提供存活探针、课程和资源空列表，以及平台信息。没有课程业务存储。 |
| [appsettings.json](CoursePlatform/Course.Api/appsettings.json) | 课程服务名称、主机名和日志设置。 |
| [Properties/launchSettings.json](CoursePlatform/Course.Api/Properties/launchSettings.json) | 本地课程服务的启动配置，监听 5092。 |

**`CoursePlatform/Course.Worker/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Course.Worker.csproj](CoursePlatform/Course.Worker/Course.Worker.csproj) | 课程后台进程使用通用宿主，不依赖智能体项目。 |
| [Program.cs](CoursePlatform/Course.Worker/Program.cs) | 注册 CourseWorker 并等待停止信号。媒体处理和学习统计尚未实现。 |

### 测试项目

**`../tests/Architecture.Tests/`**

| 文件 | 职责与维护提示 |
|---|---|
| [Architecture.Tests.csproj](../tests/Architecture.Tests/Architecture.Tests.csproj) | xUnit 测试项目，引用 Agent.Api 和 WebApplicationFactory，独立设置目标框架与文档检查。 |
| [AgentsTests.cs](../tests/Architecture.Tests/AgentsTests.cs) | 检查分层引用、匿名访问、数据库隔离、软删除、编码唯一性和重复迁移。 |
| [DatabaseConfigurationTests.cs](../tests/Architecture.Tests/DatabaseConfigurationTests.cs) | 验证默认连接、配置覆盖、非法设置、迁移标识和厂商程序集隔离。 |
| [SharedProjectTests.cs](../tests/Architecture.Tests/SharedProjectTests.cs) | 防止公共核心、向量契约引入额外依赖，检查两个 Worker 未直接依赖 Web 运行时。 |

### 共同配置项

- [global.json](../global.json) 位于仓库根目录。SDK 起始版本为 `10.0.100`，`latestFeature` 允许使用同一主次版本的较新功能带，禁用预览版 SDK。与 `Directory.Build.props` 中的 C# 语言版本设置分别生效。
- 各宿主的 `appsettings.json` 通过 `Service.Name` 标识服务，`AllowedHosts` 配置允许的主机名，`Logging.LogLevel` 设定默认和分类日志级别。
- `Properties/launchSettings.json` 中的 `profiles` 定义本地启动方案。`commandName` 指定启动方式，`applicationUrl` 配置地址，`environmentVariables` 设置进程环境，`launchBrowser` 和 `dotnetRunMessages` 控制打开浏览器与启动提示。

