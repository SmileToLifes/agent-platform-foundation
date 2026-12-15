\set ON_ERROR_STOP on

-- Run as a PostgreSQL administrator. Passwords are intentionally not assigned.
SELECT 'CREATE ROLE agent_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT'
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'agent_app')
\gexec

SELECT 'CREATE ROLE course_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT'
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'course_app')
\gexec

SELECT 'CREATE ROLE vector_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT'
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'vector_app')
\gexec

SELECT 'CREATE DATABASE agent_platform OWNER agent_app ENCODING ''UTF8'' TEMPLATE template0'
WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = 'agent_platform')
\gexec

SELECT 'CREATE DATABASE course_platform OWNER course_app ENCODING ''UTF8'' TEMPLATE template0'
WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = 'course_platform')
\gexec

SELECT 'CREATE DATABASE vector_service OWNER vector_app ENCODING ''UTF8'' TEMPLATE template0'
WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = 'vector_service')
\gexec

REVOKE ALL ON DATABASE agent_platform FROM PUBLIC;
REVOKE ALL ON DATABASE course_platform FROM PUBLIC;
REVOKE ALL ON DATABASE vector_service FROM PUBLIC;
GRANT CONNECT, TEMPORARY ON DATABASE agent_platform TO agent_app;
GRANT CONNECT, TEMPORARY ON DATABASE course_platform TO course_app;
GRANT CONNECT, TEMPORARY ON DATABASE vector_service TO vector_app;

