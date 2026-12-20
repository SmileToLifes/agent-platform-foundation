# Module Boundaries

## Agent Platform

`Dictionaries` 模块拥有业务字典定义和字典项，通过应用契约提供可选项、批量校验和历史解析。课程平台按需独立实现同一设计，不依赖 Agent 库或服务。详见[两表设计](../../docs/02-PostgreSQL数据结构设计.md#23-动态业务字典)。

`IdentityAccess`、`ModelGateway`、`Agents`、`Workflows`、`Knowledge`、`Tools`、`Publishing`、`OpenApplications`、`Runtime`、`Audit`。

每个模块一个目录。以 `src/AgentPlatform/Modules/Agents/` 为例，五个项目为 `Agents.Domain`、`Agents.Application.Contracts`、`Agents.Application`、`Agents.EntityFrameworkCore` 和 `Agents.HttpApi`。仓储接口和实现分别归 Domain/IRepositories 和 EntityFrameworkCore/Repositories。应用服务和领域服务分别使用 AppService 和 DomainService 后缀。依赖方向见[架构规则](../rules/10-architecture.mdc)，样板和验收见[实施方案](../../docs/01-技术选型与实施方案.md)第 4、5 节。

- `Workflows` 只依赖执行器抽象，不引用具体模型、向量库或 MCP SDK。
- `Knowledge` 拥有文档和分段，不拥有向量物理存储。
- `Publishing` 绑定不可变 source version，不复制可变草稿。
- `Runtime` 是所有渠道的统一执行入口，协议层不能绕过它直接调用节点。

- `Tools.Application` 按版本策略和实时权限筛选工具，`Tools.Mcp` 只消费登记的内部 MCP 服务。`Agent.McpServer` 是后续对外发布入口。
- `Runtime.Application` 通过 Tools 和 ModelGateway 的应用契约运行只读循环，`AI.ExtensionsAI` 只负责模型消息与工具声明的转换。当前由测试装配，生产接入门槛见[实施方案](../../docs/01-技术选型与实施方案.md)第 4.7 节。

## Course Platform

`Identity`、`Course`、`Resource`、`Review`、`Portal`、`Learning`、`Statistics`、`Integration`、`Audit`。

- 学生只读取 `published_version_id`。
- Resource 拥有文件元数据，Course 通过版本化引用使用资源。
- Learning Event 是追加事实，Progress 和 Daily Statistics 是可重建投影。
- 课程模块不得把智能体平台当作内部依赖。

## Shared Building Blocks

`BuildingBlocks.Core` 提供主体、审计和消息契约。`BuildingBlocks.AspNetCore` 只承载 Web 公共能力。向量请求和响应由 `VectorService.Contracts` 独立维护，禁止公共库依赖具体服务或业务模块。
