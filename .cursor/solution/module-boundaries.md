# Module Boundaries

## Agent Platform

`Identity`、`Model`、`Agent`、`Workflow`、`Knowledge`、`Tool`、`Publish`、`OpenApplication`、`Runtime`、`Audit`。

- `Workflow` 只依赖执行器抽象，不引用具体模型、向量库或 MCP SDK。
- `Knowledge` 拥有文档和分段，不拥有向量物理存储。
- `Publish` 绑定不可变 source version，不复制可变草稿。
- `Runtime` 是所有渠道的统一执行入口，协议层不能绕过它直接调用节点。

## Course Platform

`Identity`、`Course`、`Resource`、`Review`、`Portal`、`Learning`、`Statistics`、`Integration`、`Audit`。

- 学生只读取 `published_version_id`。
- Resource 拥有文件元数据，Course 通过版本化引用使用资源。
- Learning Event 是追加事实，Progress 和 Daily Statistics 是可重建投影。
- 课程模块不得把智能体平台当作内部依赖。

## Shared Building Blocks

只共享技术能力和契约，不共享业务实体：异常映射、审计接口、Outbox/Inbox、时钟、ID 生成、对象存储接口、鉴权基础组件和可观测性。

