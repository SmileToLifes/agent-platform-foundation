\set ON_ERROR_STOP on
BEGIN;

CREATE SCHEMA IF NOT EXISTS iam AUTHORIZATION course_app;
CREATE SCHEMA IF NOT EXISTS course AUTHORIZATION course_app;
CREATE SCHEMA IF NOT EXISTS resource AUTHORIZATION course_app;
CREATE SCHEMA IF NOT EXISTS learning AUTHORIZATION course_app;
CREATE SCHEMA IF NOT EXISTS runtime AUTHORIZATION course_app;
CREATE SCHEMA IF NOT EXISTS audit AUTHORIZATION course_app;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;

CREATE TABLE IF NOT EXISTS iam.user_account (
    id uuid PRIMARY KEY,
    external_id varchar(128) NOT NULL UNIQUE,
    username varchar(128) NOT NULL,
    display_name varchar(200) NOT NULL,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    row_version bigint NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS iam.organization (
    id uuid PRIMARY KEY,
    external_id varchar(128) NOT NULL UNIQUE,
    parent_id uuid REFERENCES iam.organization(id),
    name varchar(200) NOT NULL,
    path text NOT NULL,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_organization_parent ON iam.organization (parent_id);

CREATE TABLE IF NOT EXISTS course.category (
    id uuid PRIMARY KEY,
    org_id uuid NOT NULL REFERENCES iam.organization(id),
    parent_id uuid REFERENCES course.category(id),
    name varchar(200) NOT NULL,
    sort_order integer NOT NULL DEFAULT 0,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    deleted_at timestamptz
);
CREATE INDEX IF NOT EXISTS ix_course_category_parent ON course.category (org_id, parent_id, sort_order);

CREATE TABLE IF NOT EXISTS resource.file_object (
    id uuid PRIMARY KEY,
    bucket varchar(128) NOT NULL,
    object_key text NOT NULL,
    original_name varchar(500) NOT NULL,
    mime_type varchar(255) NOT NULL,
    size_bytes bigint NOT NULL CHECK (size_bytes >= 0),
    sha256 char(64) NOT NULL,
    storage_status varchar(32) NOT NULL,
    scan_status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (bucket, object_key)
);
CREATE INDEX IF NOT EXISTS ix_file_object_sha256 ON resource.file_object (sha256);

CREATE TABLE IF NOT EXISTS course.course_info (
    id uuid PRIMARY KEY,
    org_id uuid NOT NULL REFERENCES iam.organization(id),
    category_id uuid NOT NULL REFERENCES course.category(id),
    code varchar(64) NOT NULL,
    title varchar(300) NOT NULL,
    owner_id uuid NOT NULL REFERENCES iam.user_account(id),
    current_version_id uuid,
    published_version_id uuid,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    row_version bigint NOT NULL DEFAULT 1,
    deleted_at timestamptz
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_course_code_active
    ON course.course_info (org_id, code) WHERE deleted_at IS NULL;

CREATE TABLE IF NOT EXISTS course.course_version (
    id uuid PRIMARY KEY,
    course_id uuid NOT NULL REFERENCES course.course_info(id),
    version_no varchar(32) NOT NULL,
    title varchar(300) NOT NULL,
    summary text,
    description_json jsonb NOT NULL DEFAULT '{}'::jsonb,
    cover_file_id uuid REFERENCES resource.file_object(id),
    status varchar(32) NOT NULL,
    created_by uuid REFERENCES iam.user_account(id),
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (course_id, version_no)
);
ALTER TABLE course.course_info DROP CONSTRAINT IF EXISTS fk_course_current_version;
ALTER TABLE course.course_info ADD CONSTRAINT fk_course_current_version
    FOREIGN KEY (current_version_id) REFERENCES course.course_version(id);
ALTER TABLE course.course_info DROP CONSTRAINT IF EXISTS fk_course_published_version;
ALTER TABLE course.course_info ADD CONSTRAINT fk_course_published_version
    FOREIGN KEY (published_version_id) REFERENCES course.course_version(id);

CREATE TABLE IF NOT EXISTS course.chapter (
    id uuid PRIMARY KEY,
    course_version_id uuid NOT NULL REFERENCES course.course_version(id),
    parent_id uuid REFERENCES course.chapter(id),
    title varchar(300) NOT NULL,
    sort_order integer NOT NULL DEFAULT 0,
    path text NOT NULL,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_chapter_version_parent
    ON course.chapter (course_version_id, parent_id, sort_order);

CREATE TABLE IF NOT EXISTS course.content_block (
    id uuid PRIMARY KEY,
    chapter_id uuid NOT NULL REFERENCES course.chapter(id),
    block_type varchar(32) NOT NULL,
    content_json jsonb NOT NULL,
    sort_order integer NOT NULL DEFAULT 0,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_content_block_chapter ON course.content_block (chapter_id, sort_order);

CREATE TABLE IF NOT EXISTS resource.resource_info (
    id uuid PRIMARY KEY,
    org_id uuid NOT NULL REFERENCES iam.organization(id),
    title varchar(500) NOT NULL,
    owner_id uuid NOT NULL REFERENCES iam.user_account(id),
    resource_type varchar(32) NOT NULL,
    visibility varchar(32) NOT NULL,
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    row_version bigint NOT NULL DEFAULT 1,
    deleted_at timestamptz
);
CREATE INDEX IF NOT EXISTS ix_resource_org_status
    ON resource.resource_info (org_id, status, updated_at DESC);

CREATE TABLE IF NOT EXISTS resource.resource_file (
    id uuid PRIMARY KEY,
    resource_id uuid NOT NULL REFERENCES resource.resource_info(id),
    file_object_id uuid NOT NULL REFERENCES resource.file_object(id),
    version_no integer NOT NULL CHECK (version_no > 0),
    variant varchar(32) NOT NULL,
    source_file_id uuid REFERENCES resource.resource_file(id),
    status varchar(32) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (resource_id, version_no, variant)
);

CREATE TABLE IF NOT EXISTS course.course_resource (
    id uuid PRIMARY KEY,
    course_version_id uuid NOT NULL REFERENCES course.course_version(id),
    chapter_id uuid NOT NULL REFERENCES course.chapter(id),
    resource_id uuid NOT NULL REFERENCES resource.resource_info(id),
    resource_file_id uuid NOT NULL REFERENCES resource.resource_file(id),
    sort_order integer NOT NULL DEFAULT 0,
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (course_version_id, chapter_id, resource_file_id)
);

CREATE TABLE IF NOT EXISTS course.review_request (
    id uuid PRIMARY KEY,
    course_version_id uuid NOT NULL REFERENCES course.course_version(id),
    submitted_by uuid NOT NULL REFERENCES iam.user_account(id),
    status varchar(32) NOT NULL,
    current_step integer NOT NULL DEFAULT 1,
    submitted_at timestamptz NOT NULL DEFAULT now(),
    completed_at timestamptz
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_review_active_version
    ON course.review_request (course_version_id)
    WHERE status IN ('pending', 'in_review');

CREATE TABLE IF NOT EXISTS course.review_action (
    id uuid PRIMARY KEY,
    review_request_id uuid NOT NULL REFERENCES course.review_request(id),
    step_no integer NOT NULL,
    reviewer_id uuid NOT NULL REFERENCES iam.user_account(id),
    decision varchar(32) NOT NULL,
    comment text,
    acted_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS learning.course_member (
    id uuid PRIMARY KEY,
    course_id uuid NOT NULL REFERENCES course.course_info(id),
    user_id uuid NOT NULL REFERENCES iam.user_account(id),
    source varchar(64) NOT NULL,
    status varchar(32) NOT NULL,
    joined_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (course_id, user_id)
);

CREATE TABLE IF NOT EXISTS learning.learning_event (
    event_id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES iam.user_account(id),
    course_id uuid NOT NULL REFERENCES course.course_info(id),
    course_version_id uuid NOT NULL REFERENCES course.course_version(id),
    chapter_id uuid REFERENCES course.chapter(id),
    resource_id uuid REFERENCES resource.resource_info(id),
    event_type varchar(32) NOT NULL,
    position_sec integer CHECK (position_sec >= 0),
    duration_sec integer CHECK (duration_sec >= 0),
    occurred_at timestamptz NOT NULL,
    received_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_learning_event_user_course
    ON learning.learning_event (user_id, course_id, occurred_at DESC);
CREATE INDEX IF NOT EXISTS ix_learning_event_course_time
    ON learning.learning_event (course_id, occurred_at);

CREATE TABLE IF NOT EXISTS learning.progress (
    id uuid PRIMARY KEY,
    user_id uuid NOT NULL REFERENCES iam.user_account(id),
    course_id uuid NOT NULL REFERENCES course.course_info(id),
    course_version_id uuid NOT NULL REFERENCES course.course_version(id),
    chapter_id uuid NOT NULL REFERENCES course.chapter(id),
    resource_key varchar(200) NOT NULL,
    position_sec integer NOT NULL DEFAULT 0 CHECK (position_sec >= 0),
    progress numeric(7,6) NOT NULL DEFAULT 0 CHECK (progress >= 0 AND progress <= 1),
    completed_at timestamptz,
    last_at timestamptz NOT NULL DEFAULT now(),
    row_version bigint NOT NULL DEFAULT 1,
    UNIQUE (user_id, course_id, course_version_id, chapter_id, resource_key)
);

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
CREATE INDEX IF NOT EXISTS ix_course_outbox_pending
    ON runtime.outbox (next_attempt_at, id) WHERE status = 'pending';

CREATE TABLE IF NOT EXISTS audit.operation_log (
    id uuid PRIMARY KEY,
    org_id uuid,
    actor_id uuid,
    action varchar(200) NOT NULL,
    resource_type varchar(100) NOT NULL,
    resource_id varchar(200),
    trace_id varchar(128),
    result varchar(32) NOT NULL,
    detail_json jsonb NOT NULL DEFAULT '{}'::jsonb,
    created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_course_audit_org_created
    ON audit.operation_log (org_id, created_at DESC);

COMMIT;

