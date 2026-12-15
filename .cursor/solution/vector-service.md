# Vector Service Design

## Boundary

Vector Service 提供稳定内部 API，屏蔽 pgvector、Milvus 等实现差异。它不负责文档解析、不持有业务正文、不决定知识库权限，也不直接绑定 Embedding 厂商。

## API v1

| Method | Path | Purpose |
|---|---|---|
| POST | `/internal/vector/v1/indexes` | 创建逻辑索引 |
| GET | `/internal/vector/v1/indexes/{code}` | 获取活动 revision 和状态 |
| POST | `/internal/vector/v1/indexes/{code}/vectors:upsert` | 幂等批量写入 |
| POST | `/internal/vector/v1/indexes/{code}/vectors:query` | Top-K 检索 |
| POST | `/internal/vector/v1/indexes/{code}/vectors:delete` | 受控删除 |
| POST | `/internal/vector/v1/indexes/{code}/rebuild` | 创建目标 revision |
| POST | `/internal/vector/v1/indexes/{code}/activate` | 原子切换活动 revision |

调用必须包含 `workspaceId`、`knowledgeBaseId`、`indexVersion` 和 trace 信息。服务端生成物理表/集合名称，调用方不能提交连接串、物理名称或任意过滤表达式。

## Adapter Contract

```text
IVectorStoreAdapter
├── CreateIndexAsync
├── UpsertAsync
├── QueryAsync
├── DeleteAsync
├── CountAsync
├── HealthCheckAsync
└── DropIndexAsync
```

所有适配器必须保持稳定 vectorId、结构化 metadata 过滤、距离分数归一化说明、批量限制、超时和幂等语义。

## Migration

1. 创建目标 backend 的影子 revision。
2. Knowledge Worker 从 segment 事实数据重建 embedding 并批量写入目标 revision。
3. 校验向量数量、失败记录和固定测试集召回结果。
4. 开启短期双写，处理增量变化。
5. 原子切换 `active_revision`。
6. 保留旧 revision 一个回滚窗口，确认稳定后异步回收。

