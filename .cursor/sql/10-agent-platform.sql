\set ON_ERROR_STOP on
BEGIN;

CREATE SCHEMA IF NOT EXISTS iam AUTHORIZATION agent_app;
CREATE SCHEMA IF NOT EXISTS agent AUTHORIZATION agent_app;
CREATE SCHEMA IF NOT EXISTS workflow AUTHORIZATION agent_app;
CREATE SCHEMA IF NOT EXISTS knowledge AUTHORIZATION agent_app;
CREATE SCHEMA IF NOT EXISTS runtime AUTHORIZATION agent_app;
CREATE SCHEMA IF NOT EXISTS openapi AUTHORIZATION agent_app;
CREATE SCHEMA IF NOT EXISTS audit AUTHORIZATION agent_app;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;

CREATE TABLE IF NOT EXISTS iam.user_account (
    id uuid PRIMARY KEY,
    external_id varchar(128) NOT NULL UNIQUE,
    username varchar(128) NOT NULL,
    display_name varchar(200) NOT NULL,
    email varchar(320),
    status varchar(32) NOT NULL,
    last_login_at timestamptz,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    row_version bigint NOT NULL DEFAULT 1,
    deleted_at timestamptz,
    CONSTRAINT ck_user_status CHECK (status IN ('active', 'disabled', 'locked'))
);

CREATE TABLE IF NOT EXISTS iam.workspace (
    id uuid PRIMARY KEY,
    code varchar(64) NOT NULL,
    name varchar(200) NOT NULL,
    owner_id uuid REFERENCES iam.user_account(id),
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    row_version bigint NOT NULL DEFAULT 1,
    deleted_at timestamptz,
    CONSTRAINT ck_workspace_status CHECK (status IN ('active', 'disabled', 'archived'))
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_workspace_code_active
    ON iam.workspace (code) WHERE deleted_at IS NULL;

CREATE TABLE IF NOT EXISTS iam.workspace_member (
    id uuid PRIMARY KEY,
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id),
    user_id uuid NOT NULL REFERENCES iam.user_account(id),
    role_code varchar(64) NOT NULL,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (workspace_id, user_id, role_code)
);

CREATE TABLE IF NOT EXISTS agent.model_provider (
    id uuid PRIMARY KEY,
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id),
    code varchar(64) NOT NULL,
    name varchar(200) NOT NULL,
    provider_type varchar(64) NOT NULL,
    base_url text NOT NULL,
    secret_ref varchar(512) NOT NULL,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    row_version bigint NOT NULL DEFAULT 1,
    deleted_at timestamptz
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_model_provider_code_active
    ON agent.model_provider (workspace_id, code) WHERE deleted_at IS NULL;

CREATE TABLE IF NOT EXISTS agent.model (
    id uuid PRIMARY KEY,
    provider_id uuid NOT NULL REFERENCES agent.model_provider(id),
    model_code varchar(128) NOT NULL,
    name varchar(200) NOT NULL,
    model_type varchar(32) NOT NULL,
    context_length integer,
    dimension integer,
    config_json jsonb NOT NULL DEFAULT '{}'::jsonb,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (provider_id, model_code),
    CONSTRAINT ck_model_type CHECK (model_type IN ('chat', 'embedding', 'rerank')),
    CONSTRAINT ck_model_config_object CHECK (jsonb_typeof(config_json) = 'object')
);

CREATE TABLE IF NOT EXISTS agent.agent_info (
    id uuid PRIMARY KEY,
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id),
    code varchar(64) NOT NULL,
    name varchar(200) NOT NULL,
    description text,
    owner_id uuid REFERENCES iam.user_account(id),
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    row_version bigint NOT NULL DEFAULT 1,
    deleted_at timestamptz
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_agent_code_active
    ON agent.agent_info (workspace_id, code) WHERE deleted_at IS NULL;

CREATE TABLE IF NOT EXISTS agent.agent_draft (
    agent_id uuid PRIMARY KEY REFERENCES agent.agent_info(id) ON DELETE CASCADE,
    config_json jsonb NOT NULL,
    input_schema jsonb NOT NULL,
    output_schema jsonb NOT NULL,
    content_hash char(64) NOT NULL,
    row_version bigint NOT NULL DEFAULT 1,
    updated_by uuid REFERENCES iam.user_account(id),
    updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS agent.agent_version (
    id uuid PRIMARY KEY,
    agent_id uuid NOT NULL REFERENCES agent.agent_info(id),
    version_no varchar(32) NOT NULL,
    config_json jsonb NOT NULL,
    input_schema jsonb NOT NULL,
    output_schema jsonb NOT NULL,
    content_hash char(64) NOT NULL,
    created_by uuid REFERENCES iam.user_account(id),
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (agent_id, version_no)
);

CREATE TABLE IF NOT EXISTS workflow.workflow_info (
    id uuid PRIMARY KEY,
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id),
    code varchar(64) NOT NULL,
    name varchar(200) NOT NULL,
    description text,
    owner_id uuid REFERENCES iam.user_account(id),
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    row_version bigint NOT NULL DEFAULT 1,
    deleted_at timestamptz
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_workflow_code_active
    ON workflow.workflow_info (workspace_id, code) WHERE deleted_at IS NULL;

CREATE TABLE IF NOT EXISTS workflow.workflow_draft (
    workflow_id uuid PRIMARY KEY REFERENCES workflow.workflow_info(id) ON DELETE CASCADE,
    definition_json jsonb NOT NULL,
    content_hash char(64) NOT NULL,
    row_version bigint NOT NULL DEFAULT 1,
    updated_by uuid REFERENCES iam.user_account(id),
    updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS workflow.workflow_version (
    id uuid PRIMARY KEY,
    workflow_id uuid NOT NULL REFERENCES workflow.workflow_info(id),
    version_no varchar(32) NOT NULL,
    schema_version varchar(16) NOT NULL,
    definition_json jsonb NOT NULL,
    input_schema jsonb NOT NULL,
    output_schema jsonb NOT NULL,
    content_hash char(64) NOT NULL,
    created_by uuid REFERENCES iam.user_account(id),
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (workflow_id, version_no)
);

CREATE TABLE IF NOT EXISTS knowledge.knowledge_base (
    id uuid PRIMARY KEY,
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id),
    code varchar(64) NOT NULL,
    name varchar(200) NOT NULL,
    embedding_model_id uuid NOT NULL REFERENCES agent.model(id),
    dimension integer NOT NULL CHECK (dimension > 0),
    chunk_policy_json jsonb NOT NULL DEFAULT '{}'::jsonb,
    active_index_id uuid,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    row_version bigint NOT NULL DEFAULT 1,
    deleted_at timestamptz
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_knowledge_base_code_active
    ON knowledge.knowledge_base (workspace_id, code) WHERE deleted_at IS NULL;

CREATE TABLE IF NOT EXISTS knowledge.document (
    id uuid PRIMARY KEY,
    knowledge_base_id uuid NOT NULL REFERENCES knowledge.knowledge_base(id),
    title varchar(500) NOT NULL,
    object_key text NOT NULL,
    sha256 char(64) NOT NULL,
    mime_type varchar(255) NOT NULL,
    parse_status varchar(32) NOT NULL,
    indexing_status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    deleted_at timestamptz
);
CREATE INDEX IF NOT EXISTS ix_document_base_status
    ON knowledge.document (knowledge_base_id, indexing_status, created_at DESC);

CREATE TABLE IF NOT EXISTS knowledge.segment (
    id uuid PRIMARY KEY,
    document_id uuid NOT NULL REFERENCES knowledge.document(id),
    segment_no integer NOT NULL CHECK (segment_no >= 0),
    content text NOT NULL,
    token_count integer CHECK (token_count >= 0),
    metadata_json jsonb NOT NULL DEFAULT '{}'::jsonb,
    content_hash char(64) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (document_id, segment_no)
);

CREATE TABLE IF NOT EXISTS knowledge.vector_index (
    id uuid PRIMARY KEY,
    knowledge_base_id uuid NOT NULL REFERENCES knowledge.knowledge_base(id),
    index_code varchar(128) NOT NULL,
    embedding_model_id uuid NOT NULL REFERENCES agent.model(id),
    model_version varchar(128) NOT NULL,
    dimension integer NOT NULL CHECK (dimension > 0),
    distance_metric varchar(16) NOT NULL,
    active_revision varchar(64),
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (knowledge_base_id, index_code),
    CONSTRAINT ck_vector_distance CHECK (distance_metric IN ('cosine', 'l2', 'inner_product'))
);
ALTER TABLE knowledge.knowledge_base
    DROP CONSTRAINT IF EXISTS fk_knowledge_base_active_index;
ALTER TABLE knowledge.knowledge_base
    ADD CONSTRAINT fk_knowledge_base_active_index FOREIGN KEY (active_index_id)
    REFERENCES knowledge.vector_index(id);

CREATE TABLE IF NOT EXISTS knowledge.vector_record (
    id uuid PRIMARY KEY,
    vector_index_id uuid NOT NULL REFERENCES knowledge.vector_index(id),
    segment_id uuid NOT NULL REFERENCES knowledge.segment(id),
    vector_id varchar(200) NOT NULL,
    content_hash char(64) NOT NULL,
    indexed_revision varchar(64) NOT NULL,
    status varchar(32) NOT NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (vector_index_id, segment_id),
    UNIQUE (vector_id)
);

CREATE TABLE IF NOT EXISTS runtime.execution (
    id uuid PRIMARY KEY,
    execution_id varchar(128) NOT NULL UNIQUE,
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id),
    source_type varchar(32) NOT NULL,
    source_version_id uuid NOT NULL,
    caller_type varchar(32) NOT NULL,
    caller_id uuid,
    request_id varchar(200),
    request_hash char(64),
    status varchar(32) NOT NULL,
    input_json jsonb NOT NULL,
    output_ref text,
    started_at timestamptz,
    finished_at timestamptz,
    created_at timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_execution_idempotency
    ON runtime.execution (caller_id, source_type, source_version_id, request_id)
    WHERE caller_id IS NOT NULL AND request_id IS NOT NULL;
CREATE INDEX IF NOT EXISTS ix_execution_workspace_created
    ON runtime.execution (workspace_id, created_at DESC);

CREATE TABLE IF NOT EXISTS runtime.workflow_task (
    id uuid PRIMARY KEY,
    execution_id uuid NOT NULL REFERENCES runtime.execution(id),
    node_instance_path varchar(1000),
    task_type varchar(64) NOT NULL,
    status varchar(32) NOT NULL,
    available_at timestamptz NOT NULL DEFAULT now(),
    lease_until timestamptz,
    lease_owner varchar(200),
    fencing_token bigint NOT NULL DEFAULT 0,
    attempt_count integer NOT NULL DEFAULT 0,
    max_attempts integer NOT NULL DEFAULT 3,
    payload_json jsonb NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_workflow_task_ready
    ON runtime.workflow_task (available_at, id)
    WHERE status IN ('queued', 'retry');

CREATE TABLE IF NOT EXISTS runtime.outbox (
    id uuid PRIMARY KEY,
    aggregate_type varchar(100) NOT NULL,
    aggregate_id varchar(200) NOT NULL,
    event_type varchar(200) NOT NULL,
    payload_json jsonb NOT NULL,
    status varchar(32) NOT NULL DEFAULT 'pending',
    attempt_count integer NOT NULL DEFAULT 0,
    next_attempt_at timestamptz NOT NULL DEFAULT now(),
    created_at timestamptz NOT NULL DEFAULT now(),
    published_at timestamptz
);
CREATE INDEX IF NOT EXISTS ix_outbox_pending
    ON runtime.outbox (next_attempt_at, id) WHERE status = 'pending';

CREATE TABLE IF NOT EXISTS runtime.inbox (
    consumer varchar(200) NOT NULL,
    message_id varchar(200) NOT NULL,
    processed_at timestamptz NOT NULL DEFAULT now(),
    result_hash char(64),
    PRIMARY KEY (consumer, message_id)
);

CREATE TABLE IF NOT EXISTS openapi.publish_service (
    id uuid PRIMARY KEY,
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id),
    service_code varchar(128) NOT NULL UNIQUE,
    name varchar(200) NOT NULL,
    source_type varchar(32) NOT NULL,
    source_id uuid NOT NULL,
    default_version_id uuid,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS openapi.publish_version (
    id uuid PRIMARY KEY,
    publish_id uuid NOT NULL REFERENCES openapi.publish_service(id),
    version_no varchar(32) NOT NULL,
    source_version_id uuid NOT NULL,
    input_schema jsonb NOT NULL,
    output_schema jsonb NOT NULL,
    config_snapshot jsonb NOT NULL,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (publish_id, version_no)
);
ALTER TABLE openapi.publish_service
    DROP CONSTRAINT IF EXISTS fk_publish_default_version;
ALTER TABLE openapi.publish_service
    ADD CONSTRAINT fk_publish_default_version FOREIGN KEY (default_version_id)
    REFERENCES openapi.publish_version(id);

CREATE TABLE IF NOT EXISTS openapi.application (
    id uuid PRIMARY KEY,
    app_code varchar(64) NOT NULL UNIQUE,
    name varchar(200) NOT NULL,
    owner_name varchar(200) NOT NULL,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS openapi.application_credential (
    id uuid PRIMARY KEY,
    app_id uuid NOT NULL REFERENCES openapi.application(id),
    credential_type varchar(32) NOT NULL,
    key_prefix varchar(32) NOT NULL UNIQUE,
    secret_hash text NOT NULL,
    expires_at timestamptz,
    revoked_at timestamptz,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS openapi.application_grant (
    id uuid PRIMARY KEY,
    app_id uuid NOT NULL REFERENCES openapi.application(id),
    publish_id uuid NOT NULL REFERENCES openapi.publish_service(id),
    publish_version_id uuid REFERENCES openapi.publish_version(id),
    channel varchar(32) NOT NULL,
    scope_json jsonb NOT NULL DEFAULT '{}'::jsonb,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE NULLS NOT DISTINCT (app_id, publish_id, publish_version_id, channel)
);

CREATE TABLE IF NOT EXISTS audit.operation_log (
    id uuid PRIMARY KEY,
    workspace_id uuid,
    actor_type varchar(32) NOT NULL,
    actor_id varchar(200),
    action varchar(200) NOT NULL,
    resource_type varchar(100) NOT NULL,
    resource_id varchar(200),
    trace_id varchar(128),
    result varchar(32) NOT NULL,
    detail_json jsonb NOT NULL DEFAULT '{}'::jsonb,
    created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_audit_workspace_created
    ON audit.operation_log (workspace_id, created_at DESC);

COMMIT;

