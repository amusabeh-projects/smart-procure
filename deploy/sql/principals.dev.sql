-- Development principals for the docker-compose SQL Server. Run once as sa AFTER migrations.
-- Azure: replace logins with Microsoft Entra / contained users; keep the same user names,
-- because the RLS predicate checks USER_NAME() = 'app_platform'.

USE [master];
IF SUSER_ID(N'app_tenant') IS NULL CREATE LOGIN app_tenant WITH PASSWORD = 'Tenant_Dev_2026!', CHECK_POLICY = OFF;
IF SUSER_ID(N'app_platform') IS NULL CREATE LOGIN app_platform WITH PASSWORD = 'Platform_Dev_2026!', CHECK_POLICY = OFF;
GO

USE [SmartProcure];
IF USER_ID(N'app_tenant') IS NULL CREATE USER app_tenant FOR LOGIN app_tenant;
IF USER_ID(N'app_platform') IS NULL CREATE USER app_platform FOR LOGIN app_platform;
GO

-- Tenant API: data in tenant schemas only. RLS limits every row to SESSION_CONTEXT('TenantId').
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::org TO app_tenant;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::catalog TO app_tenant;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::supplier TO app_tenant;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::process TO app_tenant;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::procurement TO app_tenant;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::inventory TO app_tenant;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::common TO app_tenant;

-- Append-only tables: the tenant principal may insert and read, never change or remove.
DENY UPDATE, DELETE ON supplier.SupplierPriceHistory TO app_tenant;
DENY UPDATE, DELETE ON procurement.ApprovalActions TO app_tenant;
DENY UPDATE, DELETE ON inventory.InventoryTransactions TO app_tenant;
DENY UPDATE, DELETE ON common.AuditLogs TO app_tenant;
DENY UPDATE, DELETE ON common.BusinessEvents TO app_tenant;
DENY UPDATE, DELETE ON common.DocumentSnapshots TO app_tenant;
-- The outbox and job runs are not tenant-filtered: tenants may only add outbox messages.
DENY SELECT, UPDATE, DELETE ON common.OutboxMessages TO app_tenant;
DENY SELECT, INSERT, UPDATE, DELETE ON common.BackgroundJobRuns TO app_tenant;
GO

-- Platform API and jobs: platform + identity read/write; tenant schemas read-only (RLS bypass by user name).
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::platform TO app_platform;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::[identity] TO app_platform;
GRANT SELECT ON SCHEMA::ref TO app_platform; -- reference data changes only through migrations
GRANT SELECT ON SCHEMA::org TO app_platform;
GRANT SELECT ON SCHEMA::catalog TO app_platform;
GRANT SELECT ON SCHEMA::supplier TO app_platform;
GRANT SELECT ON SCHEMA::process TO app_platform;
GRANT SELECT ON SCHEMA::procurement TO app_platform;
GRANT SELECT ON SCHEMA::inventory TO app_platform;
GRANT SELECT ON SCHEMA::common TO app_platform;
GRANT INSERT, UPDATE ON common.OutboxMessages TO app_platform; -- platform code (sign-up, password reset) queues emails too
GRANT INSERT, UPDATE ON common.BackgroundJobRuns TO app_platform;
GRANT VIEW DEFINITION TO app_platform; -- lets the startup check read sys.security_predicates
GO
