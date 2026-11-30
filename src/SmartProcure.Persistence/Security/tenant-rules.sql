-- Hand-written database rules, applied by migrationBuilder.ApplyTenantSecurity() after tenant-security.sql.
-- Every batch is idempotent and skips tables that do not exist yet, so the script can run at any migration.
-- Trigger names must match the HasTrigger(...) declarations in the EF configurations (ProcessTriggers).
-- Status codes: 1 = Draft, 2 = Published, 3 = Retired.

-- Published / retired request type versions are frozen. Only Published -> Retired is allowed.
IF OBJECT_ID(N'[process].[RequestTypeVersions]', N'U') IS NOT NULL
EXEC(N'CREATE OR ALTER TRIGGER [process].[TR_RequestTypeVersions_Immutable]
ON [process].[RequestTypeVersions]
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT d.[Id], d.[TenantId], d.[RequestTypeId], d.[VersionNo], d.[Behavior], d.[WorkflowVersionId],
               d.[DocumentTemplateId], d.[NumberingSequenceKey], d.[PublishedAt]
        FROM deleted AS d
        WHERE d.[Status] IN (2, 3)
        EXCEPT
        SELECT i.[Id], i.[TenantId], i.[RequestTypeId], i.[VersionNo], i.[Behavior], i.[WorkflowVersionId],
               i.[DocumentTemplateId], i.[NumberingSequenceKey], i.[PublishedAt]
        FROM inserted AS i)
    OR EXISTS (
        SELECT 1
        FROM deleted AS d
        JOIN inserted AS i ON i.[Id] = d.[Id]
        WHERE (d.[Status] = 2 AND i.[Status] NOT IN (2, 3)) OR (d.[Status] = 3 AND i.[Status] <> 3))
    BEGIN
        THROW 51001, N''A published request type version cannot be changed or deleted. Create a new version.'', 1;
    END
END');
GO

-- Published / retired workflow versions are frozen. Only Published -> Retired is allowed.
IF OBJECT_ID(N'[process].[WorkflowVersions]', N'U') IS NOT NULL
EXEC(N'CREATE OR ALTER TRIGGER [process].[TR_WorkflowVersions_Immutable]
ON [process].[WorkflowVersions]
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT d.[Id], d.[TenantId], d.[WorkflowDefinitionId], d.[VersionNo], d.[ReturnBehavior], d.[PublishedAt]
        FROM deleted AS d
        WHERE d.[Status] IN (2, 3)
        EXCEPT
        SELECT i.[Id], i.[TenantId], i.[WorkflowDefinitionId], i.[VersionNo], i.[ReturnBehavior], i.[PublishedAt]
        FROM inserted AS i)
    OR EXISTS (
        SELECT 1
        FROM deleted AS d
        JOIN inserted AS i ON i.[Id] = d.[Id]
        WHERE (d.[Status] = 2 AND i.[Status] NOT IN (2, 3)) OR (d.[Status] = 3 AND i.[Status] <> 3))
    BEGIN
        THROW 51002, N''A published workflow version cannot be changed or deleted. Create a new version.'', 1;
    END
END');
GO

-- Stages of a published / retired workflow version cannot be added, changed or removed.
IF OBJECT_ID(N'[process].[WorkflowStages]', N'U') IS NOT NULL
EXEC(N'CREATE OR ALTER TRIGGER [process].[TR_WorkflowStages_Immutable]
ON [process].[WorkflowStages]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM (SELECT [WorkflowVersionId] FROM inserted UNION SELECT [WorkflowVersionId] FROM deleted) AS s
        JOIN [process].[WorkflowVersions] AS v ON v.[Id] = s.[WorkflowVersionId]
        WHERE v.[Status] IN (2, 3))
    BEGIN
        THROW 51003, N''Stages of a published workflow version cannot be changed. Create a new version.'', 1;
    END
END');
GO

-- Approver rules of a published / retired workflow version cannot be added, changed or removed.
IF OBJECT_ID(N'[process].[StageApproverRules]', N'U') IS NOT NULL
EXEC(N'CREATE OR ALTER TRIGGER [process].[TR_StageApproverRules_Immutable]
ON [process].[StageApproverRules]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM (SELECT [StageId] FROM inserted UNION SELECT [StageId] FROM deleted) AS r
        JOIN [process].[WorkflowStages] AS s ON s.[Id] = r.[StageId]
        JOIN [process].[WorkflowVersions] AS v ON v.[Id] = s.[WorkflowVersionId]
        WHERE v.[Status] IN (2, 3))
    BEGIN
        THROW 51004, N''Approvers of a published workflow version cannot be changed. Create a new version.'', 1;
    END
END');
GO

-- Conditions of a published / retired workflow version cannot be added, changed or removed.
IF OBJECT_ID(N'[process].[StageConditions]', N'U') IS NOT NULL
EXEC(N'CREATE OR ALTER TRIGGER [process].[TR_StageConditions_Immutable]
ON [process].[StageConditions]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM (SELECT [StageId] FROM inserted UNION SELECT [StageId] FROM deleted) AS c
        JOIN [process].[WorkflowStages] AS s ON s.[Id] = c.[StageId]
        JOIN [process].[WorkflowVersions] AS v ON v.[Id] = s.[WorkflowVersionId]
        WHERE v.[Status] IN (2, 3))
    BEGIN
        THROW 51005, N''Conditions of a published workflow version cannot be changed. Create a new version.'', 1;
    END
END');
GO

-- Custom fields owned by a published / retired request type version cannot be added, changed or removed.
IF OBJECT_ID(N'[process].[CustomFieldDefinitions]', N'U') IS NOT NULL
EXEC(N'CREATE OR ALTER TRIGGER [process].[TR_CustomFieldDefinitions_Immutable]
ON [process].[CustomFieldDefinitions]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM (SELECT [OwnerType], [OwnerId] FROM inserted UNION SELECT [OwnerType], [OwnerId] FROM deleted) AS f
        JOIN [process].[RequestTypeVersions] AS v ON v.[Id] = f.[OwnerId]
        WHERE f.[OwnerType] = 1 AND v.[Status] IN (2, 3))
    BEGIN
        THROW 51006, N''Fields of a published request type version cannot be changed. Create a new version.'', 1;
    END
END');
GO
