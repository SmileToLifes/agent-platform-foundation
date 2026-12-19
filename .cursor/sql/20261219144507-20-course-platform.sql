-- 课程平台独立数据库基线，恢复课程建设后再部署。
-- 整理时间（UTC） 20261219144507 · 目标库 course_platform
-- 仅在启用课程平台时使用。执行后核对课程、资源、学习等六个架构。
-- 提交前失败时回滚事务。提交后按发布前备份恢复，避免直接删表。
-- 时间字段按 UTC 约定读写。
\set ON_ERROR_STOP on
BEGIN;

CREATE SCHEMA IF NOT EXISTS iam AUTHORIZATION course_app;
CREATE SCHEMA IF NOT EXISTS course AUTHORIZATION course_app;
CREATE SCHEMA IF NOT EXISTS resource AUTHORIZATION course_app;
CREATE SCHEMA IF NOT EXISTS learning AUTHORIZATION course_app;
CREATE SCHEMA IF NOT EXISTS runtime AUTHORIZATION course_app;
CREATE SCHEMA IF NOT EXISTS audit AUTHORIZATION course_app;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;

-- 课程平台独立维护的用户账号。
CREATE TABLE IF NOT EXISTS iam.user_account (
    id uuid PRIMARY KEY, -- 记录主键
    external_id varchar(128) NOT NULL UNIQUE, -- 对接系统的原始标识
    username varchar(128) NOT NULL, -- 登录用户名
    display_name varchar(200) NOT NULL, -- 界面显示名称
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    row_version bigint NOT NULL DEFAULT 1 -- 乐观并发校验版本
);

-- 课程平台组织层级。
CREATE TABLE IF NOT EXISTS iam.organization (
    id uuid PRIMARY KEY, -- 记录主键
    external_id varchar(128) NOT NULL UNIQUE, -- 对接系统的原始标识
    parent_id uuid REFERENCES iam.organization(id), -- 树中上级节点标识
    name varchar(200) NOT NULL, -- 显示名称
    path text NOT NULL, -- 层级路径
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now() -- 最近更新时间
);
-- 按上级组织获取子组织。
CREATE INDEX IF NOT EXISTS ix_organization_parent ON iam.organization (parent_id);

-- 组织内的课程分类树。
CREATE TABLE IF NOT EXISTS course.category (
    id uuid PRIMARY KEY, -- 记录主键
    org_id uuid NOT NULL REFERENCES iam.organization(id), -- 数据隔离所属组织
    parent_id uuid REFERENCES course.category(id), -- 树中上级节点标识
    name varchar(200) NOT NULL, -- 显示名称
    sort_order integer NOT NULL DEFAULT 0, -- 同级展示顺序
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    deleted_at timestamptz -- 软删除时间，空值表示未删除
);
-- 按组织及父分类有序加载子分类。
CREATE INDEX IF NOT EXISTS ix_course_category_parent ON course.category (org_id, parent_id, sort_order);

-- 对象存储文件及扫描状态。
CREATE TABLE IF NOT EXISTS resource.file_object (
    id uuid PRIMARY KEY, -- 记录主键
    bucket varchar(128) NOT NULL, -- 对象存储桶名称
    object_key text NOT NULL, -- 存储桶内的对象键
    original_name varchar(500) NOT NULL, -- 上传时的原始文件名
    mime_type varchar(255) NOT NULL, -- 文件媒体类型
    size_bytes bigint NOT NULL CHECK (size_bytes >= 0), -- 文件大小（字节）
    sha256 char(64) NOT NULL, -- 文件内容的SHA-256摘要
    storage_status varchar(32) NOT NULL, -- 文件存储状态
    scan_status varchar(32) NOT NULL, -- 安全扫描状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    UNIQUE (bucket, object_key)
);
-- 用文件摘要查找相同内容。
CREATE INDEX IF NOT EXISTS ix_file_object_sha256 ON resource.file_object (sha256);

-- 课程主记录及编辑与发布指针。
CREATE TABLE IF NOT EXISTS course.course_info (
    id uuid PRIMARY KEY, -- 记录主键
    org_id uuid NOT NULL REFERENCES iam.organization(id), -- 数据隔离所属组织
    category_id uuid NOT NULL REFERENCES course.category(id), -- 所属课程分类
    code varchar(64) NOT NULL, -- 业务编码
    title varchar(300) NOT NULL, -- 展示标题
    owner_id uuid NOT NULL REFERENCES iam.user_account(id), -- 所有者账号标识
    current_version_id uuid, -- 教师当前编辑的版本
    published_version_id uuid, -- 学生可见的已发布版本
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    row_version bigint NOT NULL DEFAULT 1, -- 乐观并发校验版本
    deleted_at timestamptz -- 软删除时间，空值表示未删除
);
-- 同一组织内允许复用已删除课程编码。
CREATE UNIQUE INDEX IF NOT EXISTS ux_course_code_active
    ON course.course_info (org_id, code) WHERE deleted_at IS NULL;

-- 课程内容的版本化快照。
CREATE TABLE IF NOT EXISTS course.course_version (
    id uuid PRIMARY KEY, -- 记录主键
    course_id uuid NOT NULL REFERENCES course.course_info(id), -- 所属课程
    version_no varchar(32) NOT NULL, -- 对外展示的版本号
    title varchar(300) NOT NULL, -- 展示标题
    summary text, -- 课程摘要
    description_json jsonb NOT NULL DEFAULT '{}'::jsonb, -- 课程介绍的结构化内容
    cover_file_id uuid REFERENCES resource.file_object(id), -- 封面文件标识
    status varchar(32) NOT NULL, -- 当前业务状态
    created_by uuid REFERENCES iam.user_account(id), -- 创建人标识
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    UNIQUE (course_id, version_no)
);
ALTER TABLE course.course_info DROP CONSTRAINT IF EXISTS fk_course_current_version;
ALTER TABLE course.course_info ADD CONSTRAINT fk_course_current_version
    FOREIGN KEY (current_version_id) REFERENCES course.course_version(id);
ALTER TABLE course.course_info DROP CONSTRAINT IF EXISTS fk_course_published_version;
ALTER TABLE course.course_info ADD CONSTRAINT fk_course_published_version
    FOREIGN KEY (published_version_id) REFERENCES course.course_version(id);

-- 课程版本下的章节树。
CREATE TABLE IF NOT EXISTS course.chapter (
    id uuid PRIMARY KEY, -- 记录主键
    course_version_id uuid NOT NULL REFERENCES course.course_version(id), -- 关联课程版本
    parent_id uuid REFERENCES course.chapter(id), -- 树中上级节点标识
    title varchar(300) NOT NULL, -- 展示标题
    sort_order integer NOT NULL DEFAULT 0, -- 同级展示顺序
    path text NOT NULL, -- 层级路径
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now() -- 最近更新时间
);
-- 按课程版本有序读取子章节。
CREATE INDEX IF NOT EXISTS ix_chapter_version_parent
    ON course.chapter (course_version_id, parent_id, sort_order);

-- 按章节排序的图文或资源内容块。
CREATE TABLE IF NOT EXISTS course.content_block (
    id uuid PRIMARY KEY, -- 记录主键
    chapter_id uuid NOT NULL REFERENCES course.chapter(id), -- 所属章节
    block_type varchar(32) NOT NULL, -- 章节内容块类别
    content_json jsonb NOT NULL, -- 内容块的结构化数据
    sort_order integer NOT NULL DEFAULT 0, -- 同级展示顺序
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now() -- 最近更新时间
);
-- 按章节顺序加载内容块。
CREATE INDEX IF NOT EXISTS ix_content_block_chapter ON course.content_block (chapter_id, sort_order);

-- 资源基本信息与可见范围。
CREATE TABLE IF NOT EXISTS resource.resource_info (
    id uuid PRIMARY KEY, -- 记录主键
    org_id uuid NOT NULL REFERENCES iam.organization(id), -- 数据隔离所属组织
    title varchar(500) NOT NULL, -- 展示标题
    owner_id uuid NOT NULL REFERENCES iam.user_account(id), -- 所有者账号标识
    resource_type varchar(32) NOT NULL, -- 操作对象类型
    visibility varchar(32) NOT NULL, -- 资源可见范围
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    row_version bigint NOT NULL DEFAULT 1, -- 乐观并发校验版本
    deleted_at timestamptz -- 软删除时间，空值表示未删除
);
-- 按组织及状态查找最近更新的资源。
CREATE INDEX IF NOT EXISTS ix_resource_org_status
    ON resource.resource_info (org_id, status, updated_at DESC);

-- 资源原件及其派生文件。
CREATE TABLE IF NOT EXISTS resource.resource_file (
    id uuid PRIMARY KEY, -- 记录主键
    resource_id uuid NOT NULL REFERENCES resource.resource_info(id), -- 关联资源标识
    file_object_id uuid NOT NULL REFERENCES resource.file_object(id), -- 关联的实际存储文件
    version_no integer NOT NULL CHECK (version_no > 0), -- 对外展示的版本号
    variant varchar(32) NOT NULL, -- 原件或派生文件的类别
    source_file_id uuid REFERENCES resource.resource_file(id), -- 生成派生文件所用的源文件
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    UNIQUE (resource_id, version_no, variant)
);

-- 课程版本对资源文件的引用。
CREATE TABLE IF NOT EXISTS course.course_resource (
    id uuid PRIMARY KEY, -- 记录主键
    course_version_id uuid NOT NULL REFERENCES course.course_version(id), -- 关联课程版本
    chapter_id uuid NOT NULL REFERENCES course.chapter(id), -- 所属章节
    resource_id uuid NOT NULL REFERENCES resource.resource_info(id), -- 关联资源标识
    resource_file_id uuid NOT NULL REFERENCES resource.resource_file(id), -- 课程引用的具体资源文件
    sort_order integer NOT NULL DEFAULT 0, -- 同级展示顺序
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    UNIQUE (course_version_id, chapter_id, resource_file_id)
);

-- 课程版本的审核申请。
CREATE TABLE IF NOT EXISTS course.review_request (
    id uuid PRIMARY KEY, -- 记录主键
    course_version_id uuid NOT NULL REFERENCES course.course_version(id), -- 关联课程版本
    submitted_by uuid NOT NULL REFERENCES iam.user_account(id), -- 提交审核的用户
    status varchar(32) NOT NULL, -- 当前业务状态
    current_step integer NOT NULL DEFAULT 1, -- 当前审核步骤序号
    submitted_at timestamptz NOT NULL DEFAULT now(), -- 提交审核时间
    completed_at timestamptz -- 处理完成时间
);
-- 同一课程版本只能存在一条待处理或审核中的申请。
CREATE UNIQUE INDEX IF NOT EXISTS ux_review_active_version
    ON course.review_request (course_version_id)
    WHERE status IN ('pending', 'in_review');

-- 各步骤审核意见与操作记录。
CREATE TABLE IF NOT EXISTS course.review_action (
    id uuid PRIMARY KEY, -- 记录主键
    review_request_id uuid NOT NULL REFERENCES course.review_request(id), -- 所属审核申请
    step_no integer NOT NULL, -- 审核步骤序号
    reviewer_id uuid NOT NULL REFERENCES iam.user_account(id), -- 审核人标识
    decision varchar(32) NOT NULL, -- 审核结论
    comment text, -- 审核意见
    acted_at timestamptz NOT NULL DEFAULT now() -- 审核操作时间
);

-- 用户加入课程的成员关系。
CREATE TABLE IF NOT EXISTS learning.course_member (
    id uuid PRIMARY KEY, -- 记录主键
    course_id uuid NOT NULL REFERENCES course.course_info(id), -- 所属课程
    user_id uuid NOT NULL REFERENCES iam.user_account(id), -- 关联用户标识
    source varchar(64) NOT NULL, -- 课程成员关系来源
    status varchar(32) NOT NULL, -- 当前业务状态
    joined_at timestamptz NOT NULL DEFAULT now(), -- 加入课程时间
    UNIQUE (course_id, user_id)
);

-- 学习行为的原始事件。
CREATE TABLE IF NOT EXISTS learning.learning_event (
    event_id uuid PRIMARY KEY, -- 用于学习事件去重的标识
    user_id uuid NOT NULL REFERENCES iam.user_account(id), -- 关联用户标识
    course_id uuid NOT NULL REFERENCES course.course_info(id), -- 所属课程
    course_version_id uuid NOT NULL REFERENCES course.course_version(id), -- 关联课程版本
    chapter_id uuid REFERENCES course.chapter(id), -- 所属章节
    resource_id uuid REFERENCES resource.resource_info(id), -- 关联资源标识
    event_type varchar(32) NOT NULL, -- 事件类别
    position_sec integer CHECK (position_sec >= 0), -- 学习或播放位置（秒）
    duration_sec integer CHECK (duration_sec >= 0), -- 学习时长（秒）
    occurred_at timestamptz NOT NULL, -- 事件实际发生时间
    received_at timestamptz NOT NULL DEFAULT now() -- 服务端接收时间
);
-- 按用户和课程回看最近学习活动。
CREATE INDEX IF NOT EXISTS ix_learning_event_user_course
    ON learning.learning_event (user_id, course_id, occurred_at DESC);
-- 按时间区间统计单门课程的学习事件。
CREATE INDEX IF NOT EXISTS ix_learning_event_course_time
    ON learning.learning_event (course_id, occurred_at);

-- 用户在指定学习资源上的进度与断点。
CREATE TABLE IF NOT EXISTS learning.progress (
    id uuid PRIMARY KEY, -- 记录主键
    user_id uuid NOT NULL REFERENCES iam.user_account(id), -- 关联用户标识
    course_id uuid NOT NULL REFERENCES course.course_info(id), -- 所属课程
    course_version_id uuid NOT NULL REFERENCES course.course_version(id), -- 关联课程版本
    chapter_id uuid NOT NULL REFERENCES course.chapter(id), -- 所属章节
    resource_key varchar(200) NOT NULL, -- 用于汇总进度的资源键
    position_sec integer NOT NULL DEFAULT 0 CHECK (position_sec >= 0), -- 学习或播放位置（秒）
    progress numeric(7,6) NOT NULL DEFAULT 0 CHECK (progress >= 0 AND progress <= 1), -- 学习完成比例，取值0至1
    completed_at timestamptz, -- 处理完成时间
    last_at timestamptz NOT NULL DEFAULT now(), -- 最近一次学习时间
    row_version bigint NOT NULL DEFAULT 1, -- 乐观并发校验版本
    UNIQUE (user_id, course_id, course_version_id, chapter_id, resource_key)
);

-- 课程平台本地事务发件表。
CREATE TABLE IF NOT EXISTS runtime.outbox (
    id uuid PRIMARY KEY, -- 记录主键
    aggregate_type varchar(100) NOT NULL, -- 产生事件的聚合类型
    aggregate_id varchar(200) NOT NULL, -- 产生事件的聚合标识
    event_type varchar(200) NOT NULL, -- 事件类别
    payload_json jsonb NOT NULL, -- 待处理的结构化载荷
    status varchar(32) NOT NULL DEFAULT 'pending', -- 当前业务状态
    attempt_count integer NOT NULL DEFAULT 0, -- 已尝试的次数
    next_attempt_at timestamptz NOT NULL DEFAULT now(), -- 下次允许重试的时间
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    published_at timestamptz -- 发布完成时间
);
-- 按重试时间扫描课程待投递事件。
CREATE INDEX IF NOT EXISTS ix_course_outbox_pending
    ON runtime.outbox (next_attempt_at, id) WHERE status = 'pending';

-- 组织范围内的课程操作审计。
CREATE TABLE IF NOT EXISTS audit.operation_log (
    id uuid PRIMARY KEY, -- 记录主键
    org_id uuid, -- 数据隔离所属组织
    actor_id uuid, -- 操作主体标识
    action varchar(200) NOT NULL, -- 审计操作名称
    resource_type varchar(100) NOT NULL, -- 操作对象类型
    resource_id varchar(200), -- 关联资源标识
    trace_id varchar(128), -- 调用链跟踪标识
    result varchar(32) NOT NULL, -- 操作结果
    detail_json jsonb NOT NULL DEFAULT '{}'::jsonb, -- 脱敏后的操作详情
    created_at timestamptz NOT NULL DEFAULT now() -- 记录创建时间
);
-- 按组织查询最近的审计记录。
CREATE INDEX IF NOT EXISTS ix_course_audit_org_created
    ON audit.operation_log (org_id, created_at DESC);

COMMIT;

