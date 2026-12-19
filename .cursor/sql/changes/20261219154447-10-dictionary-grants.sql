-- 为字典接口分配运行权限，禁止删除历史选项或改码。
-- 目标库 agent_platform。前置条件为 V1 角色与 20261219153606_InitialDictionaries 迁移已完成。
-- 由字典表所有者执行。仅影响 agent_app 在 dictionaries 模式的权限。
-- 验证末尾权限查询的结果，前三列为真，后两列为假。
-- 回退时先停止依赖字典的写入，再按下列授权清单逐项 REVOKE 对应权限，保留历史数据。
BEGIN;
DO $check$
BEGIN
    IF current_database() <> 'agent_platform' THEN
        RAISE EXCEPTION '请连接 agent_platform';
    END IF;
END
$check$;
-- 仅允许修改显示信息、启停状态、排序和版本。
GRANT USAGE ON SCHEMA dictionaries TO agent_app;
GRANT SELECT, INSERT ON dictionaries.dictionary_definition, dictionaries.dictionary_item TO agent_app;
GRANT UPDATE (name, description, is_enabled, updated_at, updated_by, row_version)
    ON dictionaries.dictionary_definition TO agent_app;
GRANT UPDATE (name, description, is_enabled, sort_order, updated_at, updated_by, row_version)
    ON dictionaries.dictionary_item TO agent_app;
-- 审计事件在业务事务内追加，投递进程权限单独管理。
GRANT INSERT ON dictionaries.outbox TO agent_app;
COMMIT;
SELECT has_table_privilege('agent_app', 'dictionaries.dictionary_definition', 'SELECT') AS can_read,
       has_column_privilege('agent_app', 'dictionaries.dictionary_item', 'sort_order', 'UPDATE') AS can_sort,
       has_table_privilege('agent_app', 'dictionaries.outbox', 'INSERT') AS can_audit,
       has_column_privilege('agent_app', 'dictionaries.dictionary_item', 'code', 'UPDATE') AS can_recode,
       has_table_privilege('agent_app', 'dictionaries.dictionary_item', 'DELETE') AS can_delete;
