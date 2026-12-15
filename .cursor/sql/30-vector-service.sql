\set ON_ERROR_STOP on
BEGIN;

CREATE EXTENSION IF NOT EXISTS vector;
CREATE SCHEMA IF NOT EXISTS control AUTHORIZATION vector_app;
CREATE SCHEMA IF NOT EXISTS store AUTHORIZATION vector_app;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;

CREATE TABLE IF NOT EXISTS control.backend (
    id uuid PRIMARY KEY,
    backend_code varchar(64) NOT NULL UNIQUE,
    backend_type varchar(32) NOT NULL,
    endpoint_ref varchar(512),
    secret_ref varchar(512),
    config_json jsonb NOT NULL DEFAULT '{}'::jsonb,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_backend_type CHECK (backend_type IN ('pgvector', 'milvus'))
);

CREATE TABLE IF NOT EXISTS control.logical_index (
    id uuid PRIMARY KEY,
    index_code varchar(128) NOT NULL,
    workspace_id uuid NOT NULL,
    knowledge_base_id uuid NOT NULL,
    dimension integer NOT NULL CHECK (dimension > 0),
    distance_metric varchar(16) NOT NULL,
    active_revision varchar(64),
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    row_version bigint NOT NULL DEFAULT 1,
    UNIQUE (workspace_id, index_code),
    CONSTRAINT ck_logical_index_metric CHECK (distance_metric IN ('cosine', 'l2', 'inner_product'))
);
CREATE INDEX IF NOT EXISTS ix_logical_index_knowledge_base
    ON control.logical_index (workspace_id, knowledge_base_id);

CREATE TABLE IF NOT EXISTS control.index_revision (
    id uuid PRIMARY KEY,
    logical_index_id uuid NOT NULL REFERENCES control.logical_index(id),
    revision varchar(64) NOT NULL,
    backend_id uuid NOT NULL REFERENCES control.backend(id),
    physical_index_name varchar(200) NOT NULL,
    embedding_model varchar(200) NOT NULL,
    model_version varchar(128) NOT NULL,
    status varchar(32) NOT NULL,
    vector_count bigint NOT NULL DEFAULT 0 CHECK (vector_count >= 0),
    created_at timestamptz NOT NULL DEFAULT now(),
    activated_at timestamptz,
    retired_at timestamptz,
    UNIQUE (logical_index_id, revision),
    UNIQUE (backend_id, physical_index_name)
);

CREATE TABLE IF NOT EXISTS control.migration_job (
    id uuid PRIMARY KEY,
    logical_index_id uuid NOT NULL REFERENCES control.logical_index(id),
    source_revision varchar(64),
    target_revision varchar(64) NOT NULL,
    phase varchar(32) NOT NULL,
    status varchar(32) NOT NULL,
    checkpoint_json jsonb NOT NULL DEFAULT '{}'::jsonb,
    validation_json jsonb NOT NULL DEFAULT '{}'::jsonb,
    started_at timestamptz,
    finished_at timestamptz,
    created_at timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_vector_migration_active
    ON control.migration_job (logical_index_id)
    WHERE status IN ('queued', 'running', 'validating', 'dual_write', 'activating');

CREATE TABLE IF NOT EXISTS control.idempotency_record (
    caller_id varchar(200) NOT NULL,
    idempotency_key varchar(200) NOT NULL,
    request_hash char(64) NOT NULL,
    response_ref text,
    status varchar(32) NOT NULL,
    expires_at timestamptz NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (caller_id, idempotency_key)
);

-- The adapter creates one physical table/collection per index revision so the
-- vector dimension and ANN index can be fixed and tuned independently.
-- Example generated shape (do not use a caller-provided table name):
-- CREATE TABLE store.idx_<server_generated_name> (
--   vector_id varchar(200) PRIMARY KEY,
--   segment_id uuid NOT NULL,
--   embedding vector(1536) NOT NULL,
--   metadata_json jsonb NOT NULL,
--   content_hash char(64) NOT NULL,
--   updated_at timestamptz NOT NULL DEFAULT now()
-- );
-- CREATE INDEX ... USING hnsw (embedding vector_cosine_ops);

COMMIT;

