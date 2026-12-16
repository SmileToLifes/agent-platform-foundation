# Cursor Project Context

所有手写代码遵循[中文注释规范](rules/05-comments.mdc)，覆盖接口、成员、前端组件、测试和 SQL。

本目录为 Cursor 提供项目级规则、架构方案、数据库基线、运维手册、发布流程和实施计划。

```text
.cursor/
├── rules/          # Cursor 项目规则（.mdc）
├── solution/       # 架构与模块方案
├── sql/            # PostgreSQL 初始化与迁移基线
├── operations/     # 部署、监控、备份恢复
├── release/        # 发布流程和检查清单
└── plan/           # 路线图和迭代计划
```

权威需求基线为仓库 `docs/` 下的技术方案与数据结构设计。当本目录内容与已确认的需求或 ADR 冲突时，先停止实现并更新设计，不要静默选择其中一个版本。

