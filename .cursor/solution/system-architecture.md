# System Architecture

## Deployment Units

| Unit | Responsibility |
|---|---|
| `Agent.Api` | 智能体平台管理接口 |
| `Agent.OpenGateway` | REST、SSE、异步任务和 OpenAPI 插件入口 |
| `Agent.McpServer` | MCP 授权、工具发现和调用适配 |
| `Agent.Worker` | 工作流、知识索引、回调与恢复任务 |
| `Agent.VectorService` | 逻辑索引、版本路由、向量存储适配和切换 |
| `Course.Api` | 管理端、教师端和学生端业务接口 |
| `Course.Worker` | 预览转换、学习聚合和后台任务 |

第一期可在同一仓库构建，但按以上单元独立容器化。管理入口、开放入口和 Worker 不共享进程内状态。

## Data Ownership

| Owner | Database | Object Storage |
|---|---|---|
| Agent Platform | `agent_platform` | `agent-knowledge`, `agent-files` |
| Course Platform | `course_platform` | `course-cover`, `course-resources`, `course-preview` |
| Vector Service | `vector_service` 或外部向量引擎 | 无业务原文所有权 |

Agent 默认使用 PostgreSQL，按 `Database:Modules:<Module>` 覆盖平台连接名、驱动和超时。提供程序和模块迁移包由宿主显式注册。目前仅 Agents 接入 PostgreSQL，其他引擎需完成[数据库适配验收](../../docs/01-技术选型与实施方案.md)。

## Core Flow

1. Knowledge Worker 解析文件并持久化 segment。
2. Worker 调用 Model Gateway 获取 embedding。
3. Worker 调用 Vector Service 批量写入稳定 `vectorId`。
4. 查询时先完成知识库授权，再调用 Vector Service。
5. Vector Service 返回 `segmentId + score`，Knowledge 模块从业务库读取正文并再次做权限过滤。

## Reliability

- 业务事务与 Outbox 同时提交。
- Outbox Publisher 使用 publisher confirm 投递 RabbitMQ。
- 消费者用 Inbox/业务唯一键去重，成功提交后 ACK。
- Worker 任务使用租约和 fencing token，旧 Worker 不得覆盖新结果。
- 对外副作用不承诺 exactly-once，依靠幂等键或人工核对状态处理。

