-- Run with sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -i this-file.sql.
SET NOCOUNT ON;
SET XACT_ABORT OFF;
IF DB_NAME() <> N'VirixaAI_Validation'
    THROW 51000, 'Run only against VirixaAI_Validation.', 1;

BEGIN TRANSACTION;
DECLARE @org uniqueidentifier = NEWID(), @otherOrg uniqueidentifier = NEWID(),
        @template uniqueidentifier = NEWID(), @flow uniqueidentifier = NEWID(),
        @v1 uniqueidentifier = NEWID(), @v2 uniqueidentifier = NEWID(),
        @step1 uniqueidentifier = NEWID(), @step2 uniqueidentifier = NEWID(),
        @run1 uniqueidentifier = NEWID(), @run2 uniqueidentifier = NEWID(),
        @attempt uniqueidentifier = NEWID(), @plan uniqueidentifier = NEWID(),
        @subscription uniqueidentifier = NEWID(), @period1 uniqueidentifier = NEWID(),
        @period2 uniqueidentifier = NEWID(), @grant1 uniqueidentifier = NEWID(),
        @grant2 uniqueidentifier = NEWID(), @hold uniqueidentifier = NEWID(),
        @key nvarchar(160) = CONVERT(nvarchar(36), NEWID()),
        @now datetimeoffset = SYSUTCDATETIME();
DECLARE @end datetimeoffset = DATEADD(day, 1, @now),
        @nextEnd datetimeoffset = DATEADD(day, 2, @now);

BEGIN TRY
    INSERT dbo.Organizations (Id, Name, TimeZone, Status, CreatedAt, UpdatedAt)
    VALUES (@org, 'Integrity fixture', 'UTC', 'Active', @now, @now),
           (@otherOrg, 'Other tenant', 'UTC', 'Active', @now, @now);
    INSERT dbo.WorkflowTemplates (Id, Name, Category, Description, Status, CreatedAt, UpdatedAt)
    VALUES (@template, @key, 'Test', 'Relational integrity', 'Active', @now, @now);
    INSERT dbo.Workflows (Id, OrganizationId, WorkflowTemplateId, Name, Status, CreatedAt, UpdatedAt)
    VALUES (@flow, @org, @template, 'Test workflow', 'Active', @now, @now);
    INSERT dbo.WorkflowVersions (Id, OrganizationId, WorkflowId, VersionNumber, ConfigurationJson, CreatedAt)
    VALUES (@v1, @org, @flow, 1, '{}', @now), (@v2, @org, @flow, 2, '{}', @now);
    INSERT dbo.WorkflowSteps (Id, OrganizationId, WorkflowVersionId, Name, StepType, ExecutionOrder, ConfigurationJson, RequiresApproval, CreatedAt)
    VALUES (@step1, @org, @v1, 'Step 1', 'Test', 1, '{}', 0, @now),
           (@step2, @org, @v2, 'Step 2', 'Test', 1, '{}', 0, @now);
    INSERT dbo.WorkflowExecutions (Id, OrganizationId, WorkflowId, WorkflowVersionId, TriggerType, CorrelationId, IdempotencyKey, Status, CreatedAt)
    VALUES (@run1, @org, @flow, @v1, 'Test', NEWID(), @key, 'Pending', @now),
           (@run2, @org, @flow, @v1, 'Test', NEWID(), CONCAT(@key, '-2'), 'Pending', @now);
    INSERT dbo.AutomationPlans (Id, Name, MonthlyPrice, Currency, MonthlyWorkflowExecutions, MonthlyAiCredits, MaxActiveWorkflows, MaxIntegrations, MaxTeamMembers, IsActive, CreatedAt)
    VALUES (@plan, @key, 0, 'USD', 1, 1, 1, 1, 1, 0, @now);
    INSERT dbo.OrganizationSubscriptions (Id, OrganizationId, AutomationPlanId, Status, CurrentPeriodStart, CurrentPeriodEnd, CreatedAt, UpdatedAt)
    VALUES (@subscription, @org, @plan, 'Test', @now, @end, @now, @now);
    INSERT dbo.BillingPeriods (Id, OrganizationId, OrganizationSubscriptionId, StartsAt, EndsAt, CreatedAt)
    VALUES (@period1, @org, @subscription, @now, @end, @now),
           (@period2, @org, @subscription, @end, @nextEnd, @now);
    INSERT dbo.CreditGrants (Id, OrganizationId, BillingPeriodId, Granted, Available, ExpiresAt, CreatedAt)
    VALUES (@grant1, @org, @period1, 1, 1, @end, @now),
           (@grant2, @org, @period2, 1, 1, @nextEnd, @now);
    INSERT dbo.UsageReservations (Id, OrganizationId, BillingPeriodId, WorkflowExecutionId, ReservedCredits, Status, IdempotencyKey, ExpiresAt, CreatedAt)
    VALUES (@hold, @org, @period1, @run1, 1, 'Held', @key, @end, @now);
    INSERT dbo.WorkflowStepExecutions (Id, OrganizationId, WorkflowVersionId, WorkflowExecutionId, WorkflowStepId, Status, AttemptNumber, CreatedAt)
    VALUES (@attempt, @org, @v1, @run1, @step1, 'Pending', 1, @now);
    INSERT dbo.AiUsageLogs (Id, OrganizationId, WorkflowExecutionId, WorkflowStepExecutionId, Provider, Model, OperationKey, InputTokens, OutputTokens, CachedTokens, ActualCost, Currency, CreditsConsumed, Status, CreatedAt)
    VALUES (NEWID(), @org, @run1, @attempt, 'Mock', 'Mock', @key, 0, 0, 0, 0, 'USD', 0, 'Recorded', @now);
    INSERT dbo.ReservationAllocations (Id, OrganizationId, BillingPeriodId, UsageReservationId, CreditGrantId, Credits, CreatedAt)
    VALUES (NEWID(), @org, @period1, @hold, @grant1, 1, @now);

    BEGIN TRY
        UPDATE dbo.WorkflowExecutions SET OrganizationId = @otherOrg WHERE Id = @run2;
        THROW 51001, 'Accepted cross-tenant execution.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 547 OR CHARINDEX('FK_WorkflowExecutions_', ERROR_MESSAGE()) = 0 THROW;
    END CATCH;

    BEGIN TRY
        UPDATE dbo.WorkflowStepExecutions SET WorkflowStepId = @step2 WHERE Id = @attempt;
        THROW 51001, 'Accepted step in another version.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 547 OR CHARINDEX('FK_WorkflowStepExecutions_WorkflowSteps_', ERROR_MESSAGE()) = 0 THROW;
    END CATCH;

    BEGIN TRY
        UPDATE dbo.AiUsageLogs SET WorkflowExecutionId = @run2 WHERE OrganizationId = @org;
        THROW 51001, 'Accepted usage from another execution.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 547 OR CHARINDEX('FK_AiUsageLogs_WorkflowStepExecutions_', ERROR_MESSAGE()) = 0 THROW;
    END CATCH;

    BEGIN TRY
        UPDATE dbo.ReservationAllocations SET CreditGrantId = @grant2 WHERE OrganizationId = @org;
        THROW 51001, 'Accepted allocation from another period.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 547 OR CHARINDEX('FK_ReservationAllocations_CreditGrants_', ERROR_MESSAGE()) = 0 THROW;
    END CATCH;

    BEGIN TRY
        UPDATE dbo.ReservationAllocations SET Credits = 0 WHERE OrganizationId = @org;
        THROW 51001, 'Accepted nonpositive allocation.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 547 OR CHARINDEX('CK_ReservationAllocations_PositiveCredits', ERROR_MESSAGE()) = 0 THROW;
    END CATCH;

    BEGIN TRY
        UPDATE dbo.UsageReservations SET ReservedCredits = 0 WHERE Id = @hold;
        THROW 51001, 'Accepted nonpositive reservation.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 547 OR CHARINDEX('CK_UsageReservations_ValidAmountAndExpiry', ERROR_MESSAGE()) = 0 THROW;
    END CATCH;

    BEGIN TRY
        UPDATE dbo.BillingPeriods SET EndsAt = StartsAt WHERE Id = @period2;
        THROW 51001, 'Accepted empty billing period.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 547 OR CHARINDEX('CK_BillingPeriods_ValidWindow', ERROR_MESSAGE()) = 0 THROW;
    END CATCH;

    BEGIN TRY
        UPDATE dbo.WorkflowExecutions SET IdempotencyKey = @key WHERE Id = @run2;
        THROW 51001, 'Accepted duplicate execution key.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 2601 OR CHARINDEX('IX_WorkflowExecutions_OrganizationId_IdempotencyKey', ERROR_MESSAGE()) = 0 THROW;
    END CATCH;

    ROLLBACK TRANSACTION;
    PRINT 'Passed valid inserts and eight rejection cases. Fixtures rolled back.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
