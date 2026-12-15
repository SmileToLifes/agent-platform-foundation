# Backend Skeleton

## Projects

| Project | Role |
|---|---|
| `BuildingBlocks` | API response, request ID, health and vector contracts |
| `Agent.Api` | 智能体平台管理 API 骨架 |
| `Agent.Worker` | 工作流、知识库、回调任务 Worker 骨架 |
| `VectorService.Api` | 内部向量服务 API；当前为内存适配器占位 |
| `Course.Api` | 课程资源平台 API 骨架 |
| `Course.Worker` | 课程媒体、预览和统计 Worker 骨架 |

## Run

```powershell
dotnet build .\src\Backend.sln
dotnet run --project .\src\AgentPlatform\Agent.Api
dotnet run --project .\src\AgentPlatform\VectorService.Api
dotnet run --project .\src\CoursePlatform\Course.Api
```

默认仅提供健康检查和模块占位 API。数据库、CAS、RabbitMQ、对象存储和真实 pgvector 适配器将在后续迭代接入，不能把当前内存向量适配器当作生产实现。

