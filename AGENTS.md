# 仓库强制规范

全仓库遵守 [项目上下文](.cursor/rules/00-project-context.mdc)、[中文注释](.cursor/rules/05-comments.mdc)、[模块边界](.cursor/rules/10-architecture.mdc) 和 [业务字典](.cursor/rules/15-business-dictionary.mdc)。按文件范围同时执行 `.cursor/rules/` 下的后端、前端、数据库和安全测试规则。

- 所有手写 C#（含测试）执行 [项目级强制规范](docs/03-项目级强制规范.md) 和 [契约规则](.cursor/rules/21-csharp-contracts.mdc)。业务方法只传一个具名业务对象，使用显式属性，禁止位置记录和主构造函数。
- 可配置业务选项按 [数据库设计 §2.3](docs/02-PostgreSQL数据结构设计.md#23-动态业务字典) 使用两表字典。设计变更同步维护实施方案和相关规则。
- 每次数据库设计或实现变更都在同一次修改中更新[数据库设计方案](docs/02-PostgreSQL数据结构设计.md)的相关章节、进度和变更记录。涉及实际结构时同步维护字段字典，按[数据库规则](.cursor/rules/40-postgresql.mdc)检查。
- 提交前逐项核对变更范围内的规范、兼容性和测试。不得新增违规或用全局禁用诊断规避检查。
