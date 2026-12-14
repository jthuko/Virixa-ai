using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Models.Automation;
using Virixa.Api.Usage;

namespace Virixa.Api.Controllers;

public sealed partial class OrganizationsController
{
    private const string LeadOps = "LeadOps";
    internal const string QueuedIntakeMessage = "LeadOpsRunIntake";
    private static readonly Guid LeadOpsTemplateId = new("3075b731-b80d-4673-a80d-bcb006a7a6e8");
    private static readonly string[] QualificationFields =
        ["emailDomain", "company", "source", "region", "service", "budget", "urgency", "message", "email", "phone", "name"];

    [HttpGet("{organizationId:guid}/leadops/workflows")]
    public async Task<ActionResult<List<WorkflowView>>> ListLeadOpsWorkflows(Guid organizationId, CancellationToken cancellationToken)
    {
        if (await GetRole(organizationId, cancellationToken) is null) return NotFound();

        return await db.Set<Workflow>().AsNoTracking()
            .Where(workflow => workflow.OrganizationId == organizationId && workflow.WorkflowTemplateId == LeadOpsTemplateId)
            .OrderBy(workflow => workflow.Name)
            .Select(workflow => new WorkflowView(workflow.Id, workflow.Name, workflow.Status))
            .ToListAsync(cancellationToken);
    }


    [HttpGet("{organizationId:guid}/leadops/workflows/{workflowId:guid}")]
    public async Task<IActionResult> GetPublishedLeadOpsWorkflow(Guid organizationId, Guid workflowId, CancellationToken ct)
    {
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();
        var config = await (from version in db.Set<WorkflowVersion>()
            join workflow in db.Set<Workflow>() on new { version.OrganizationId, Id = version.WorkflowId }
                equals new { workflow.OrganizationId, workflow.Id }
            where version.OrganizationId == organizationId && version.WorkflowId == workflowId && version.PublishedAt != null
                && workflow.WorkflowTemplateId == LeadOpsTemplateId
            orderby version.VersionNumber descending
            select version.ConfigurationJson).FirstOrDefaultAsync(ct);
        return config is null ? NotFound() : Ok(JsonSerializer.Deserialize<PublishLeadOpsRequest>(config));
    }

    [HttpPost("{organizationId:guid}/leadops/workflows")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<WorkflowView>> PublishLeadOpsWorkflow(
        Guid organizationId, PublishLeadOpsRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        // The template lock serializes first-time template creation across tenants.
        await LockResource("Virixa:LeadOpsTemplate", cancellationToken);
        await usage.LockOrganization(organizationId, cancellationToken);
        var role = await GetRole(organizationId, cancellationToken);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();

        if (request.UsePrivateOrchestration && (!request.RequiresApproval || !LeadOpsOrchestration.Configured(settings)))
            return BadRequest("Private orchestration requires approval and a configured executor.");
        if (request.UseAiForAmbiguousLeads && ai is null) return BadRequest("AI simulation is unavailable.");
        if (!IsValidConfiguration(request)) return BadRequest("Invalid qualification or assignment configuration.");
        var targets = request.Assignments.Select(rule => rule.AccountId).ToHashSet();
        if (request.ApprovalAccountId is Guid approver) targets.Add(approver);
        if (await Memberships.CountAsync(member => member.OrganizationId == organizationId
                && member.Status == Active && targets.Contains(member.UserId), cancellationToken) != targets.Count)
            return BadRequest("Every assignment target must be an active member.");

        var now = DateTimeOffset.UtcNow;
        var entitlement = await entitlements.FindCurrent(organizationId, now, cancellationToken);
        if (entitlement is null) return StatusCode(StatusCodes.Status402PaymentRequired);

        Workflow? workflow;
        if (request.WorkflowId is Guid workflowId)
        {
            workflow = await db.Set<Workflow>().SingleOrDefaultAsync(item => item.OrganizationId == organizationId
                && item.WorkflowTemplateId == LeadOpsTemplateId && item.Id == workflowId, cancellationToken);
            if (workflow is null) return NotFound();
        }
        else
        {
            workflow = new Workflow { Id = Guid.NewGuid(), OrganizationId = organizationId, WorkflowTemplateId = LeadOpsTemplateId };
            db.Add(workflow);
        }

        if (workflow.Status != Active &&
            await db.Set<Workflow>().CountAsync(item => item.OrganizationId == organizationId
                && item.Status == Active, cancellationToken) >= entitlement.MaxActiveWorkflows)
            return Conflict("Active workflow allowance is exhausted.");

        if (!await db.Set<WorkflowTemplate>().AnyAsync(template => template.Id == LeadOpsTemplateId, cancellationToken))
            db.Add(new WorkflowTemplate { Id = LeadOpsTemplateId, Name = LeadOps, Category = "Lead management", Status = Active });

        workflow.Name = request.Name.Trim();
        workflow.Status = Active;
        workflow.UpdatedAt = now;
        var previous = await db.Set<WorkflowVersion>()
            .Where(item => item.OrganizationId == organizationId && item.WorkflowId == workflow.Id)
            .MaxAsync(item => (int?)item.VersionNumber, cancellationToken) ?? 0;
        var version = new WorkflowVersion
        {
            Id = Guid.NewGuid(), OrganizationId = organizationId, WorkflowId = workflow.Id,
            VersionNumber = previous + 1, ConfigurationJson = JsonSerializer.Serialize(request), PublishedAt = now
        };
        db.Add(version);
        db.Add(new WorkflowStep
        {
            Id = Guid.NewGuid(), OrganizationId = organizationId, WorkflowVersionId = version.Id,
            Name = "Deterministic qualification and assignment", StepType = "Qualify", ExecutionOrder = 1,
            ConfigurationJson = "{}"
        });
        if (request.RequiresApproval)
            db.Add(new WorkflowStep
            {
                Id = Guid.NewGuid(), OrganizationId = organizationId, WorkflowVersionId = version.Id,
                Name = "Finalize lead after approval", StepType = "Finalize", ExecutionOrder = 2,
                ConfigurationJson = "{}", RequiresApproval = true
            });
        RecordAudit(organizationId, workflow.Id, "LeadOpsVersionPublished", nameof(Workflow));
        RecordAudit(organizationId, request.WorkflowId ?? organizationId, DraftPublished, nameof(Workflow));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new WorkflowView(workflow.Id, workflow.Name, workflow.Status);
    }

    [HttpPost("{organizationId:guid}/leadops/workflows/{workflowId:guid}/leads")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<IntakeView>> SubmitLead(Guid organizationId, Guid workflowId, LeadInput request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
            return BadRequest("An Idempotency-Key of up to 128 characters is required.");

        return await SubmitWithAdmission(organizationId, workflowId, request, idempotencyKey, "manual", UserId, cancellationToken);
    }


    [AllowAnonymous]
    [EnableRateLimiting("LeadIntake")]
    [RequestSizeLimit(16_384)]
    [HttpPost("{organizationId:guid}/leadops/workflows/{workflowId:guid}/intake/{source}")]
    public async Task<ActionResult<IntakeView>> SubmitSignedLead(Guid organizationId, Guid workflowId, string source,
        [FromServices] IConfiguration settings, CancellationToken cancellationToken)
    {
        if (source is not ("webhook" or "website-form")) return NotFound();
        var secret = settings[$"LeadOps:IntakeKeys:{organizationId:N}:{workflowId:N}:{source}"];
        var eventId = Request.Headers["X-Virixa-Event"].ToString();
        var timestamp = Request.Headers["X-Virixa-Timestamp"].ToString();
        var signature = Request.Headers["X-Virixa-Signature"].ToString();
        var now = DateTimeOffset.UtcNow;
        if (!SignedLeadIntake.ValidHeaders(eventId, timestamp, signature, now) || string.IsNullOrEmpty(secret))
            return Unauthorized();
        if (!Request.HasJsonContentType()) return StatusCode(StatusCodes.Status415UnsupportedMediaType);

        using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer, cancellationToken);
        if (!SignedLeadIntake.Verify(secret, organizationId, workflowId, source, eventId, timestamp, signature, buffer.ToArray()))
            return Unauthorized();

        LeadInput? payload;
        try
        {
            buffer.Position = 0;
            payload = await JsonSerializer.DeserializeAsync<LeadInput>(buffer, SignedIntakeJson, cancellationToken);
        }
        catch (JsonException)
        {
            return BadRequest("Invalid lead payload.");
        }

        if (payload is null) return BadRequest("A lead payload is required.");
        if (!TryValidateModel(payload)) return ValidationProblem(ModelState);
        return await SubmitWithAdmission(organizationId, workflowId, payload, eventId, source, null, cancellationToken);
    }

    private static readonly JsonSerializerOptions SignedIntakeJson = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private void RecordIntakeDenial(Guid organizationId, Guid workflowId, Guid? actorId, string action) =>
        db.Add(new AuditLog
        {
            OrganizationId = organizationId, EntityId = workflowId, EntityType = nameof(Workflow),
            UserId = actorId, Action = action, CorrelationId = Guid.NewGuid()
        });

    private async Task<ActionResult<IntakeView>> SubmitWithAdmission(Guid organizationId, Guid workflowId, LeadInput request,
        string idempotencyKey, string source, Guid? actorId, CancellationToken ct)
    {
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(ct);
        waiting.CancelAfter(TimeSpan.FromSeconds(20));
        RateLimitLease lease;
        try { lease = await admission.Acquire(waiting.Token); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return IntakeBusy(); }

        using (lease)
        {
            if (!lease.IsAcquired) return IntakeBusy();
            for (var attempt = 1; ; attempt++)
            {
                try { return await SubmitLeadCore(organizationId, workflowId, request, idempotencyKey, source, actorId, ct); }
                catch (Exception error) when (!ct.IsCancellationRequested && IsIntakeContention(error))
                {
                    db.ChangeTracker.Clear();
                    if (attempt >= 3) return IntakeBusy();
                    await Task.Delay(Random.Shared.Next(25, 126) * attempt, ct);
                }
            }
        }
    }

    private ObjectResult IntakeBusy()
    {
        Response.Headers.RetryAfter = "2";
        return StatusCode(StatusCodes.Status503ServiceUnavailable, "Lead intake is busy. Retry using the same operation key.");
    }

    private static bool IsIntakeContention(Exception error)
    {
        for (Exception? current = error; current is not null; current = current.InnerException)
        {
            if (current is SqlException { Number: -2 or 1205 or 1222 or 51000 }) return true;
        }
        return false;
    }

    private async Task<ActionResult<IntakeView>> SubmitLeadCore(Guid organizationId, Guid workflowId, LeadInput request,
        string idempotencyKey, string source, Guid? actorId, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var email = Normalize(request.Email);
        var phone = NormalizePhone(request.Phone);
        if (name.Length == 0 || (email.Length == 0 && phone.Length == 0))
            return BadRequest("Lead name and an email or phone are required.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        await usage.LockOrganization(organizationId, cancellationToken);
        if (actorId.HasValue)
        {
            if (await GetRole(organizationId, cancellationToken) is null) return NotFound();
        }
        else if (!await Organizations.AnyAsync(organization => organization.Id == organizationId
                     && organization.Status == Active, cancellationToken))
        {
            return NotFound();
        }

        var operationKey = Hash($"{source}:{actorId?.ToString("N") ?? workflowId.ToString("N")}:{idempotencyKey}");
        var fingerprint = Hash(JsonSerializer.Serialize(new { workflowId, request }));
        var deduplicated = await db.Set<WebhookEvent>().SingleOrDefaultAsync(item =>
            item.OrganizationId == organizationId && item.Source == LeadOps && item.ExternalId == operationKey, cancellationToken);
        if (deduplicated is not null)
        {
            var receipt = await db.Set<AuditLog>().Where(entry => entry.OrganizationId == organizationId
                && entry.EntityId == deduplicated.Id && entry.Action == "LeadOpsDuplicateContact")
                .Select(entry => entry.MetadataJson).SingleAsync(cancellationToken);
            var original = JsonSerializer.Deserialize<IntakeReceipt>(receipt!)!;
            return original.Fingerprint == fingerprint
                ? new IntakeView(original.LeadId, null, true)
                : Conflict("The idempotency key was already used for a different payload.");
        }

        var prior = await db.Set<WorkflowExecution>().SingleOrDefaultAsync(item => item.OrganizationId == organizationId
            && item.IdempotencyKey == operationKey, cancellationToken);
        if (prior is not null)
        {
            var receipts = await db.Set<AuditLog>().Where(entry => entry.OrganizationId == organizationId
                    && entry.EntityId == prior.Id && (entry.Action == "LeadOpsIntakeCompleted" || entry.Action == "LeadOpsIntakeQueued"))
                .Select(entry => new { entry.Action, entry.MetadataJson }).ToListAsync(cancellationToken);
            var completed = receipts.SingleOrDefault(entry => entry.Action == "LeadOpsIntakeCompleted");
            var queued = receipts.SingleOrDefault(entry => entry.Action == "LeadOpsIntakeQueued");
            if (completed is not null)
            {
                var original = JsonSerializer.Deserialize<IntakeReceipt>(completed.MetadataJson!)!;
                return original.Fingerprint == fingerprint ? new IntakeView(original.LeadId, prior.Id, true)
                    : Conflict("The idempotency key was already used for a different payload.");
            }
            if (queued is not null && JsonSerializer.Deserialize<string>(queued.MetadataJson!) == fingerprint)
                return QueuedResult(prior);
            return Conflict("The idempotency key was already used for a different payload.");
        }

        var now = DateTimeOffset.UtcNow;
        var paidPeriod = await entitlements.FindCurrent(organizationId, now, cancellationToken);
        if (paidPeriod is null)
        {
            RecordIntakeDenial(organizationId, workflowId, actorId, "LeadOpsIntakeDeniedNoEntitlement");
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return StatusCode(StatusCodes.Status402PaymentRequired);
        }

        var version = await (from workflow in db.Set<Workflow>()
            join published in db.Set<WorkflowVersion>() on new { workflow.OrganizationId, WorkflowId = workflow.Id }
                equals new { published.OrganizationId, published.WorkflowId }
            where workflow.OrganizationId == organizationId && workflow.Id == workflowId
                && workflow.Status == Active && workflow.WorkflowTemplateId == LeadOpsTemplateId && published.PublishedAt != null
            orderby published.VersionNumber descending
            select published).FirstOrDefaultAsync(cancellationToken);
        if (version is null) return NotFound();

        var duplicate = await db.Set<Lead>()
            .Where(lead => lead.OrganizationId == organizationId &&
                ((email.Length > 0 && lead.Email == email) || (phone.Length > 0 && lead.Phone == phone)))
            .OrderBy(lead => lead.CreatedAt).ThenBy(lead => lead.Id).Select(lead => (Guid?)lead.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (duplicate is Guid existingId)
        {
            var receipt = new WebhookEvent
            {
                Id = Guid.NewGuid(), OrganizationId = organizationId, Source = LeadOps, ExternalId = operationKey,
                CorrelationId = Guid.NewGuid(), Status = "Deduplicated"
            };
            db.Add(receipt);
            db.Add(new AuditLog
            {
                OrganizationId = organizationId, UserId = actorId, EntityId = receipt.Id, EntityType = nameof(WebhookEvent),
                Action = "LeadOpsDuplicateContact", CorrelationId = receipt.CorrelationId,
                MetadataJson = JsonSerializer.Serialize(new IntakeReceipt(fingerprint, existingId))
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new IntakeView(existingId, null, true);
        }

        var asynchronous = Request.Headers["Prefer"].ToString().Split(',',
            StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Contains("respond-async", StringComparer.OrdinalIgnoreCase);
        var minuteAgo = now.AddMinutes(-1);
        var intakeLimit = Math.Clamp(settings.GetValue("LeadOps:OrganizationIntakePerMinute", 120), 1, 10000);
        var recent = await db.Set<WorkflowExecution>().CountAsync(row => row.OrganizationId == organizationId
            && row.CreatedAt > minuteAgo && (row.TriggerType == "manual" || row.TriggerType == "webhook" || row.TriggerType == "website-form"),
            cancellationToken);
        if (recent >= intakeLimit)
        {
            Response.Headers.RetryAfter = "60";
            return StatusCode(StatusCodes.Status429TooManyRequests);
        }

        if (asynchronous && !await CanQueueIntake(organizationId, cancellationToken))
        {
            Response.Headers.RetryAfter = "5";
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "The workflow queue is at capacity.");
        }

        var execution = new WorkflowExecution
        {
            Id = Guid.NewGuid(), OrganizationId = organizationId, WorkflowId = workflowId, WorkflowVersionId = version.Id,
            TriggerType = source, CorrelationId = Guid.NewGuid(), IdempotencyKey = operationKey, Status = asynchronous ? "Queued" : "Running",
            StartedAt = asynchronous ? null : now
        };
        var reservation = await usage.ReserveWorkflow(execution, paidPeriod.Id, paidPeriod.EndsAt,
            paidPeriod.MonthlyWorkflowExecutions, now, cancellationToken);
        if (reservation is null)
        {
            RecordIntakeDenial(organizationId, workflowId, actorId, "LeadOpsIntakeDeniedNoAllowance");
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Conflict("Workflow execution allowance is exhausted or unavailable.");
        }

        if (asynchronous)
        {
            EnqueueIntake(execution, request, actorId, fingerprint, now);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return QueuedResult(execution);
        }

        var result = await ProcessAdmittedLead(execution, version, reservation, request, actorId, fingerprint, now, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<bool> CanQueueIntake(Guid organizationId, CancellationToken ct)
    {
        await usage.LockPlatformUsage(ct);
        var queued = db.Set<OutboxMessage>().Where(row => row.MessageType == QueuedIntakeMessage && row.DispatchedAt == null);
        var globalLimit = Math.Clamp(settings.GetValue("LeadOps:GlobalIntakeQueueCapacity", 2000), 1, 100000);
        var tenantLimit = Math.Clamp(settings.GetValue("LeadOps:OrganizationIntakeQueueCapacity", 250), 1, globalLimit);
        return await queued.CountAsync(ct) < globalLimit &&
            await queued.CountAsync(row => row.OrganizationId == organizationId, ct) < tenantLimit;
    }

    private void EnqueueIntake(WorkflowExecution execution, LeadInput request, Guid? actorId,
        string fingerprint, DateTimeOffset now)
    {
        var organizationId = execution.OrganizationId;
        db.Add(new OutboxMessage
        {
            OrganizationId = organizationId, MessageType = QueuedIntakeMessage, CorrelationId = execution.CorrelationId,
            OperationKey = "leadops-intake:" + execution.Id.ToString("N"),
            PayloadJson = JsonSerializer.Serialize(new QueuedIntake(execution.Id, request, actorId, fingerprint)),
            AvailableAt = now
        });
        db.Add(new AuditLog
        {
            OrganizationId = organizationId, UserId = actorId, EntityType = nameof(WorkflowExecution), EntityId = execution.Id,
            Action = "LeadOpsIntakeQueued", CorrelationId = execution.CorrelationId, MetadataJson = JsonSerializer.Serialize(fingerprint)
        });
    }

    private AcceptedAtActionResult QueuedResult(WorkflowExecution execution) =>
        AcceptedAtAction(nameof(GetLeadOpsExecution), new { execution.OrganizationId, executionId = execution.Id },
            new { executionId = execution.Id, execution.Status });

    private async Task<IntakeView> ProcessAdmittedLead(WorkflowExecution execution, WorkflowVersion version,
        UsageReservation reservation, LeadInput request, Guid? actorId, string fingerprint, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var organizationId = execution.OrganizationId;
        var source = execution.TriggerType;
        var name = request.Name.Trim();
        var email = Normalize(request.Email);
        var phone = NormalizePhone(request.Phone);
        var configuration = JsonSerializer.Deserialize<PublishLeadOpsRequest>(version.ConfigurationJson)!;
        var (evaluations, score, assignment) = await EvaluateRules(organizationId, configuration, request, source, cancellationToken);
        var step = await db.Set<WorkflowStep>().SingleAsync(item => item.OrganizationId == organizationId
            && item.WorkflowVersionId == version.Id && item.StepType == "Qualify", cancellationToken);
        var completedQualificationAt = DateTimeOffset.UtcNow;
        execution.Status = configuration.RequiresApproval ? "AwaitingApproval" : "Succeeded";
        execution.CompletedAt = configuration.RequiresApproval ? null : completedQualificationAt;
        var lead = new Lead
        {
            Id = Guid.NewGuid(), OrganizationId = organizationId, Source = source, FullName = name,
            Email = email.Length == 0 ? null : email, Phone = phone.Length == 0 ? null : phone, CompanyName = request.Company?.Trim(),
            Message = request.Message?.Trim(), QualificationScore = score,
            AssignedToUserId = assignment?.AccountId,
            Status = configuration.RequiresApproval ? "AwaitingApproval" : assignment is not null ? "Assigned" : score >= configuration.QualificationThreshold ? "Qualified" : "NeedsReview"
        };
        db.Add(lead);
        if (!configuration.RequiresApproval && assignment is not null)
            db.Add(new Notification
            {
                OrganizationId = organizationId, UserId = assignment.AccountId, Type = "LeadAssigned",
                Message = "A new lead was assigned to you."
            });
        var qualification = new WorkflowStepExecution
        {
            Id = Guid.NewGuid(), OrganizationId = organizationId, WorkflowExecutionId = execution.Id, WorkflowVersionId = version.Id,
            WorkflowStepId = step.Id, AttemptNumber = 1, Status = "Succeeded", StartedAt = now, CompletedAt = completedQualificationAt
        };
        db.Add(qualification);
        var aiRequired = configuration.UseAiForAmbiguousLeads && assignment is null
            && score < configuration.QualificationThreshold && !string.IsNullOrWhiteSpace(request.Message);
        var aiDecision = aiRequired ? await AnalyzeAmbiguousLead(execution, qualification, reservation, request.Message!, cancellationToken) : null;
        db.Add(new LeadActivity
        {
            OrganizationId = organizationId, LeadId = lead.Id, WorkflowExecutionId = execution.Id,
            ActivityType = "Qualified", Description = $"Qualification scored {score}. Assignment {(assignment is null ? "did not match" : "matched")}."
        });
        db.Add(new AuditLog
        {
            OrganizationId = organizationId, UserId = actorId, Action = "LeadOpsIntakeCompleted", EntityType = nameof(WorkflowExecution),
            EntityId = execution.Id, CorrelationId = execution.CorrelationId,
            MetadataJson = JsonSerializer.Serialize(new IntakeReceipt(fingerprint, lead.Id))
        });
        db.Add(new AuditLog
        {
            OrganizationId = organizationId, UserId = actorId, Action = "LeadOpsRulesEvaluated", EntityType = nameof(WorkflowExecution),
            EntityId = execution.Id, CorrelationId = execution.CorrelationId,
            MetadataJson = JsonSerializer.Serialize(new { evaluations, score, assignmentPriority = assignment?.Priority, aiRequired, aiDecision })
        });
        if (configuration.RequiresApproval)
        {
            var finalize = await db.Set<WorkflowStep>().SingleAsync(item => item.OrganizationId == organizationId
                && item.WorkflowVersionId == version.Id && item.RequiresApproval, cancellationToken);
            var pending = new WorkflowStepExecution
            {
                Id = Guid.NewGuid(), OrganizationId = organizationId, WorkflowExecutionId = execution.Id,
                WorkflowVersionId = version.Id, WorkflowStepId = finalize.Id, AttemptNumber = 1, Status = "AwaitingApproval"
            };
            db.Add(pending);
            var reviewer = configuration.ApprovalAccountId;
            if (reviewer.HasValue && !await Memberships.AnyAsync(member => member.OrganizationId == organizationId
                    && member.UserId == reviewer && member.Status == Active, cancellationToken))
                reviewer = null;
            var approval = new ApprovalRequest
            {
                Id = Guid.NewGuid(), OrganizationId = organizationId, WorkflowExecutionId = execution.Id,
                WorkflowStepExecutionId = pending.Id, Status = "Pending", AssignedToUserId = reviewer,
                RequestedAt = completedQualificationAt
            };
            db.Add(approval);
            if (reviewer is Guid reviewerId)
                db.Add(new Notification
                {
                    OrganizationId = organizationId, UserId = reviewerId, Type = "ApprovalRequested",
                    Message = "A LeadOps workflow is waiting for your approval."
                });
            db.Add(new LeadActivity
            {
                OrganizationId = organizationId, LeadId = lead.Id, WorkflowExecutionId = execution.Id,
                ActivityType = "ApprovalRequested", Description = "Lead finalization is awaiting approval."
            });
            db.Add(new AuditLog
            {
                OrganizationId = organizationId, UserId = actorId, EntityId = approval.Id, EntityType = nameof(ApprovalRequest),
                Action = "LeadOpsApprovalRequested", CorrelationId = execution.CorrelationId
            });
        }
        await usage.Resolve(reservation, new UsageAccounting.UsageOutcome("Settled", 1, 0, 0),
            completedQualificationAt, cancellationToken);
        return new IntakeView(lead.Id, execution.Id, false);
    }

    private async Task<(RuleEvaluation[] Evaluations, int Score, AssignmentRule? Assignment)> EvaluateRules(
        Guid organizationId, PublishLeadOpsRequest configuration, LeadInput request, string source, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var email = Normalize(request.Email);
        var phone = NormalizePhone(request.Phone);
        var fields = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["name"] = name, ["email"] = email, ["phone"] = phone, ["emailDomain"] = email.Split('@').Last(),
            ["company"] = Normalize(request.Company), ["source"] = source, ["region"] = Normalize(request.Region),
            ["service"] = Normalize(request.Service), ["urgency"] = Normalize(request.Urgency),
            ["message"] = Normalize(request.Message), ["budget"] = request.Budget?.ToString(CultureInfo.InvariantCulture) ?? ""
        };
        var evaluations = configuration.Qualification.OrderBy(rule => rule.Priority)
            .Select(rule => new RuleEvaluation(rule.Field, rule.Operator, rule.Priority, rule.Points, Matches(rule, fields))).ToArray();
        var score = evaluations.Where(rule => rule.Matched).Sum(rule => rule.Points);
        var targetIds = configuration.Assignments.Select(rule => rule.AccountId).Distinct().ToArray();
        var activeTargets = await Memberships.Where(member => member.OrganizationId == organizationId
                && member.Status == Active && targetIds.Contains(member.UserId))
            .Select(member => member.UserId).ToListAsync(cancellationToken);
        var assignment = configuration.Assignments.OrderBy(rule => rule.Priority).FirstOrDefault(rule =>
            activeTargets.Contains(rule.AccountId) && (rule.MinimumScore is null || score >= rule.MinimumScore)
            && (rule.Service is null || fields["service"] == Normalize(rule.Service))
            && (rule.Region is null || fields["region"] == Normalize(rule.Region)));
        return (evaluations, score, assignment);
    }

    [HttpPost("{organizationId:guid}/leadops/workflows/evaluate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EvaluateLeadOpsSample(Guid organizationId, WorkflowSample request, CancellationToken ct)
    {
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();
        if (request.Source is not ("manual" or "website-form" or "webhook") || !IsValidConfiguration(request.Configuration))
            return BadRequest("Check the selected source and rule configuration.");

        var (evaluations, score, assignment) = await EvaluateRules(organizationId, request.Configuration, request.Lead, request.Source, ct);
        return Ok(new
        {
            evaluations, score, assigneeId = assignment?.AccountId, assignmentPriority = assignment?.Priority,
            status = request.Configuration.RequiresApproval ? "AwaitingApproval" :
                assignment is not null ? "Assigned" : score >= request.Configuration.QualificationThreshold ? "Qualified" : "NeedsReview"
        });
    }

    public sealed record WorkflowSample([Required] PublishLeadOpsRequest Configuration, [Required] LeadInput Lead,
        [Required, StringLength(20)] string Source);

    private sealed record RuleEvaluation(string Field, string Operator, int Priority, int Points, bool Matched);

    internal async Task RunQueuedIntake(OutboxMessage message, string? failure, int maxAttempts, DateTimeOffset now,
        CancellationToken ct)
    {
        var payload = JsonSerializer.Deserialize<QueuedIntake>(message.PayloadJson) ?? throw new InvalidOperationException("Missing queued intake.");
        var execution = await db.Set<WorkflowExecution>().SingleAsync(row => row.OrganizationId == message.OrganizationId
            && row.Id == payload.ExecutionId && row.CorrelationId == message.CorrelationId, ct);
        if (execution.Status is not ("Queued" or "RetryScheduled"))
        {
            Complete();
            return;
        }

        var reservationKey = "workflow:" + execution.Id.ToString("N");
        var reservation = await db.Set<UsageReservation>().SingleAsync(row => row.OrganizationId == message.OrganizationId
            && row.WorkflowExecutionId == execution.Id && row.IdempotencyKey == reservationKey, ct);
        var period = await entitlements.FindCurrent(message.OrganizationId, now, ct);
        var eligible = period?.Id == reservation.BillingPeriodId && reservation.Status == "Held" && reservation.ExpiresAt > now
            && await Organizations.AnyAsync(row => row.Id == execution.OrganizationId && row.Status == Active, ct);
        if (eligible && payload.ActorId is Guid actor)
            eligible = await Memberships.AnyAsync(member => member.OrganizationId == message.OrganizationId
                && member.UserId == actor && member.Status == Active, ct);

        if (eligible && failure is not null && message.Attempts < maxAttempts)
        {
            execution.Status = "RetryScheduled";
            return;
        }

        if (!eligible || failure is not null)
        {
            if (reservation.Status == "Held")
                await usage.Resolve(reservation, new UsageAccounting.UsageOutcome("Released", 0, 0, 0), now, ct);
            execution.Status = "Failed";
            execution.ErrorMessage = eligible ? failure : "AdmissionExpired";
            execution.CompletedAt = now;
            Complete();
            return;
        }

        var version = await db.Set<WorkflowVersion>().SingleAsync(row => row.OrganizationId == message.OrganizationId
            && row.WorkflowId == execution.WorkflowId && row.Id == execution.WorkflowVersionId, ct);
        var email = Normalize(payload.Request.Email);
        var phone = NormalizePhone(payload.Request.Phone);
        var duplicate = await db.Set<Lead>().Where(lead => lead.OrganizationId == message.OrganizationId
                && ((email.Length > 0 && lead.Email == email) || (phone.Length > 0 && lead.Phone == phone)))
            .OrderBy(lead => lead.CreatedAt).ThenBy(lead => lead.Id).Select(lead => (Guid?)lead.Id).FirstOrDefaultAsync(ct);
        if (duplicate is Guid leadId)
        {
            await usage.Resolve(reservation, new UsageAccounting.UsageOutcome("Released", 0, 0, 0), now, ct);
            execution.Status = "Succeeded";
            execution.CompletedAt = now;
            db.Add(new AuditLog
            {
                OrganizationId = message.OrganizationId, UserId = payload.ActorId, EntityType = nameof(WorkflowExecution),
                EntityId = execution.Id, Action = "LeadOpsIntakeCompleted", CorrelationId = execution.CorrelationId,
                MetadataJson = JsonSerializer.Serialize(new IntakeReceipt(payload.Fingerprint, leadId))
            });
        }
        else
        {
            execution.Status = "Running";
            execution.StartedAt = now;
            await ProcessAdmittedLead(execution, version, reservation, payload.Request, payload.ActorId, payload.Fingerprint, now, ct);
        }
        Complete();

        void Complete()
        {
            message.DispatchedAt = now;
            message.PayloadJson = "{}";
        }
    }

    private async Task<bool> CancelQueuedIntake(WorkflowExecution execution, Guid actor, DateTimeOffset now, CancellationToken ct)
    {
        var organizationId = execution.OrganizationId;
        var key = "leadops-intake:" + execution.Id.ToString("N");
        var message = await db.Set<OutboxMessage>().SingleOrDefaultAsync(row => row.OrganizationId == organizationId
            && row.OperationKey == key && row.MessageType == QueuedIntakeMessage && row.DispatchedAt == null, ct);
        if (message is null) return false;

        var reservationKey = "workflow:" + execution.Id.ToString("N");
        var hold = await db.Set<UsageReservation>().SingleAsync(row => row.OrganizationId == organizationId
            && row.WorkflowExecutionId == execution.Id && row.IdempotencyKey == reservationKey, ct);
        if (hold.Status == "Held")
            await usage.Resolve(hold, new UsageAccounting.UsageOutcome("Cancelled", 0, 0, 0), now, ct);
        execution.Status = "Cancelled";
        execution.CompletedAt = now;
        message.DispatchedAt = now;
        message.PayloadJson = "{}";
        message.LeaseOwnerId = null;
        message.LeaseExpiresAt = null;
        db.Add(new AuditLog
        {
            OrganizationId = organizationId, UserId = actor, EntityId = execution.Id,
            EntityType = nameof(WorkflowExecution), CorrelationId = execution.CorrelationId, Action = "LeadOpsIntakeCancelled"
        });
        return true;
    }

    private sealed record QueuedIntake(Guid ExecutionId, LeadInput Request, Guid? ActorId, string Fingerprint);

    [HttpGet("{organizationId:guid}/leadops/leads")]
    public async Task<ActionResult<List<LeadView>>> ListLeads(Guid organizationId, [FromQuery] string? search,
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int size = 25, CancellationToken cancellationToken = default, string? source = null, string sort = "newest")
    {
        if (await GetRole(organizationId, cancellationToken) is null) return NotFound();
        if (page is < 1 or > 2000 || size is < 1 or > 100 || search?.Length > 200 || status?.Length > 40 || source is not (null or "manual" or "webhook" or "website-form" or "scheduled") || sort is not ("newest" or "oldest" or "score" or "activity"))
            return BadRequest();

        var leads = db.Set<Lead>().AsNoTracking().Where(lead => lead.OrganizationId == organizationId);
        if (!string.IsNullOrWhiteSpace(search))
            leads = leads.Where(lead => lead.FullName.Contains(search) || (lead.Email != null && lead.Email.Contains(search))
                || (lead.CompanyName != null && lead.CompanyName.Contains(search)));
        if (!string.IsNullOrWhiteSpace(status)) leads = leads.Where(lead => lead.Status == status);

        if (source is not null) leads = leads.Where(lead => lead.Source == source);
        var ordered = sort switch
        {
            "oldest" => leads.OrderBy(lead => lead.CreatedAt),
            "score" => leads.OrderByDescending(lead => lead.QualificationScore),
            "activity" => leads.OrderByDescending(lead => lead.UpdatedAt),
            _ => leads.OrderByDescending(lead => lead.CreatedAt)
        };
        return await ordered.ThenBy(lead => lead.Id).Skip((page - 1) * size).Take(size)
            .Select(lead => new LeadView(lead.Id, lead.FullName, lead.Email, lead.CompanyName, lead.Source,
                lead.Status, lead.QualificationScore, lead.AssignedToUserId, lead.CreatedAt, lead.UpdatedAt)).ToListAsync(cancellationToken);
    }

    [HttpGet("{organizationId:guid}/leadops/leads/{leadId:guid}")]
    public async Task<IActionResult> GetLead(Guid organizationId, Guid leadId, CancellationToken cancellationToken)
    {
        if (await GetRole(organizationId, cancellationToken) is null) return NotFound();
        var lead = await db.Set<Lead>().Where(item => item.OrganizationId == organizationId && item.Id == leadId)
            .Select(item => new { item.Id, item.FullName, item.Email, item.Phone, item.CompanyName, item.Source,
                item.Status, item.QualificationScore, item.AssignedToUserId, item.CreatedAt, item.UpdatedAt, item.Message }).SingleOrDefaultAsync(cancellationToken);
        if (lead is null) return NotFound();
        var activities = await db.Set<LeadActivity>().Where(item => item.OrganizationId == organizationId && item.LeadId == leadId)
            .OrderByDescending(item => item.CreatedAt).Take(100)
            .Select(item => new { item.ActivityType, item.Description, item.WorkflowExecutionId, item.CreatedAt }).ToListAsync(cancellationToken);
        var assignee = await (from member in Memberships
            join account in db.Set<Account>() on member.UserId equals account.Id
            where member.OrganizationId == organizationId && member.UserId == lead.AssignedToUserId && member.Status == Active
            select account.Email).SingleOrDefaultAsync(cancellationToken);
        return Ok(new { lead, activities, assignee });
    }



    [HttpPost("{organizationId:guid}/leadops/leads/{leadId:guid}/notes")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLeadNote(Guid organizationId, Guid leadId, LeadNote request, CancellationToken ct)
    {
        var text = request.Text.Trim();
        if (text.Length == 0) return BadRequest();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await usage.LockOrganization(organizationId, ct);
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        var lead = await db.Set<Lead>().SingleOrDefaultAsync(row => row.OrganizationId == organizationId && row.Id == leadId, ct);
        if (lead is null) return NotFound();
        if (role is not (Owner or Administrator) && lead.AssignedToUserId != UserId) return Forbid();

        lead.UpdatedAt = DateTimeOffset.UtcNow;
        db.Add(new LeadActivity { OrganizationId = organizationId, LeadId = lead.Id, ActivityType = "NoteAdded", Description = text });
        RecordAudit(organizationId, lead.Id, "LeadOpsNoteAdded", nameof(Lead));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpPut("{organizationId:guid}/leadops/leads/{leadId:guid}/assignment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeLeadAssignment(Guid organizationId, Guid leadId, LeadAssignment request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await usage.LockOrganization(organizationId, ct);
        var role = await GetRole(organizationId, ct);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();
        var lead = await db.Set<Lead>().SingleOrDefaultAsync(row => row.OrganizationId == organizationId && row.Id == leadId, ct);
        if (lead is null) return NotFound();
        if (lead.Status is not ("Qualified" or "Assigned" or "NeedsReview")) return Conflict("Resolve the existing decision before reassigning this lead.");
        if (request.AccountId is Guid accountId && !await Memberships.AnyAsync(row => row.OrganizationId == organizationId
            && row.UserId == accountId && row.Status == Active, ct)) return BadRequest("Select an active team member.");
        if (lead.AssignedToUserId == request.AccountId) return NoContent();

        lead.AssignedToUserId = request.AccountId;
        lead.Status = request.AccountId is null ? "NeedsReview" : "Assigned";
        lead.UpdatedAt = DateTimeOffset.UtcNow;
        db.Add(new LeadActivity
        {
            OrganizationId = organizationId, LeadId = lead.Id, ActivityType = "AssignmentChanged",
            Description = request.AccountId is null ? "Assignment cleared by an authorized operator." : "Assignment changed by an authorized operator."
        });
        RecordAudit(organizationId, lead.Id, "LeadOpsAssignmentChanged", nameof(Lead));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    public sealed record LeadNote([Required, StringLength(500)] string Text);
    public sealed record LeadAssignment(Guid? AccountId);

    [HttpGet("{organizationId:guid}/leadops/executions")]
    public async Task<IActionResult> ListLeadOpsExecutions(Guid organizationId, CancellationToken cancellationToken, string? status = null, string? source = null, Guid? workflowId = null, Guid? leadId = null, int days = 0)
    {
        if (await GetRole(organizationId, cancellationToken) is null) return NotFound();

        if (status?.Length > 48 || source is not (null or "manual" or "webhook" or "website-form" or "scheduled")
            || days is not (0 or 7 or 30 or 90)) return BadRequest();
        var since = DateTimeOffset.UtcNow.AddDays(-days);
        var query = LeadOpsExecutions(organizationId);
        if (status is not null) query = query.Where(row => row.Status == status);
        if (source is not null) query = query.Where(row => row.TriggerType == source);
        if (workflowId.HasValue) query = query.Where(row => row.WorkflowId == workflowId);
        if (days > 0) query = query.Where(row => row.CreatedAt >= since);
        if (leadId.HasValue) query = query.Where(row => db.Set<LeadActivity>().Any(activity =>
            activity.OrganizationId == organizationId && activity.LeadId == leadId && activity.WorkflowExecutionId == row.Id));

        return Ok(await query.OrderByDescending(execution => execution.CreatedAt)
            .ThenBy(execution => execution.Id).Take(100)
            .Select(execution => new { execution.Id, execution.WorkflowId, execution.WorkflowVersionId,
                execution.TriggerType, execution.Status, execution.CorrelationId, execution.CreatedAt,
                WorkflowName = db.Set<Workflow>().Where(row => row.OrganizationId == organizationId && row.Id == execution.WorkflowId).Select(row => row.Name).Single() })
            .ToListAsync(cancellationToken));
    }

    [HttpGet("{organizationId:guid}/leadops/executions/{executionId:guid}")]
    public async Task<IActionResult> GetLeadOpsExecution(Guid organizationId, Guid executionId, CancellationToken cancellationToken)
    {
        var role = await GetRole(organizationId, cancellationToken);
        if (role is null) return NotFound();

        var execution = await LeadOpsExecutions(organizationId).Where(item => item.Id == executionId)
            .Select(item => new { item.Id, item.WorkflowId, item.WorkflowVersionId,
                item.TriggerType, item.Status, item.CorrelationId, item.StartedAt, item.CompletedAt, item.CreatedAt, item.ErrorMessage })
            .SingleOrDefaultAsync(cancellationToken);
        if (execution is null) return NotFound();

        var steps = await (from attempt in db.Set<WorkflowStepExecution>()
            join step in db.Set<WorkflowStep>() on new { attempt.OrganizationId, StepId = attempt.WorkflowStepId }
                equals new { step.OrganizationId, StepId = step.Id }
            where attempt.OrganizationId == organizationId && attempt.WorkflowExecutionId == executionId
            orderby step.ExecutionOrder, attempt.AttemptNumber
            select new { step.Name, attempt.AttemptNumber, attempt.Status, attempt.StartedAt, attempt.CompletedAt, attempt.ErrorMessage })
            .ToListAsync(cancellationToken);
        var decisions = await db.Set<AuditLog>().Where(entry => entry.OrganizationId == organizationId &&
                entry.EntityId == executionId && entry.Action == "LeadOpsRulesEvaluated")
            .Select(entry => entry.MetadataJson).SingleOrDefaultAsync(cancellationToken);
        var actor = UserId;
        var canManage = role is Owner or Administrator;
        var approvals = await db.Set<ApprovalRequest>().Where(item => item.OrganizationId == organizationId
                && item.WorkflowExecutionId == executionId)
            .Select(item => new
            {
                item.Id, item.Status, item.RequestedAt, item.ResolvedAt,
                DecisionReason = canManage || item.AssignedToUserId == actor ? item.DecisionReason : null
            }).ToListAsync(cancellationToken);
        var retryRows = await db.Set<AuditLog>().Where(entry => entry.OrganizationId == organizationId
                && entry.EntityId == executionId && (entry.Action == "LeadOpsFinalizationRetryScheduled" || entry.Action == "LeadOpsIntakeRetryScheduled"))
            .OrderBy(entry => entry.CreatedAt).ThenBy(entry => entry.Id).Select(entry => entry.MetadataJson)
            .ToListAsync(cancellationToken);
        var retryHistory = retryRows.Where(json => json is not null).Select(json => JsonSerializer.Deserialize<JsonElement>(json!));
        var consumption = await db.Set<UsageReservation>().Where(hold => hold.OrganizationId == organizationId
                && hold.WorkflowExecutionId == executionId)
            .GroupBy(hold => hold.WorkflowExecutionId)
            .Select(holds => new
            {
                WorkflowUnits = holds.Sum(hold => hold.ConsumedWorkflowUnits),
                AiCredits = holds.Sum(hold => hold.ConsumedCredits),
                CostUsd = holds.Sum(hold => hold.ConsumedCostUsd)
            }).SingleOrDefaultAsync(cancellationToken);
        return Ok(new
        {
            execution, steps, approvals, retryHistory, usage = consumption,
            decisions = decisions is null ? (JsonElement?)null : JsonSerializer.Deserialize<JsonElement>(decisions)
        });
    }

    private IQueryable<WorkflowExecution> LeadOpsExecutions(Guid organizationId) =>
        db.Set<WorkflowExecution>().Where(execution => execution.OrganizationId == organizationId &&
            db.Set<Workflow>().Any(workflow => workflow.OrganizationId == organizationId &&
                workflow.Id == execution.WorkflowId && workflow.WorkflowTemplateId == LeadOpsTemplateId));

    private async Task LockResource(string resource, CancellationToken cancellationToken) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 5000;
            IF @result < 0 THROW 51000, 'Unable to acquire the LeadOps lock.', 1;
            """, cancellationToken);

    private static bool IsValidConfiguration(PublishLeadOpsRequest request) =>
        !string.IsNullOrWhiteSpace(request.Name)
        && request.Qualification.All(rule => rule is not null && QualificationFields.Contains(rule.Field)
            && (rule.Operator == "present"
                || ((rule.Operator is "equals" or "contains") && !string.IsNullOrWhiteSpace(rule.Value))
                || (rule.Operator == "minimum" && rule.Field == "budget" && TryParseBudget(rule.Value, out _))))
        && (request.RequiresApproval || request.ApprovalAccountId is null)
        && request.ApprovalAccountId != Guid.Empty
        && request.Assignments.All(rule => rule is not null && rule.AccountId != Guid.Empty)
        && request.Qualification.Select(rule => rule.Priority).Distinct().Count() == request.Qualification.Length
        && request.Assignments.Select(rule => rule.Priority).Distinct().Count() == request.Assignments.Length;

    private static bool Matches(QualificationRule rule, Dictionary<string, string> fields)
    {
        var value = fields[rule.Field];
        var expected = Normalize(rule.Value);
        return rule.Operator switch
        {
            "present" => value.Length > 0,
            "equals" => value.Equals(expected, StringComparison.OrdinalIgnoreCase),
            "contains" => value.Contains(expected, StringComparison.OrdinalIgnoreCase),
            "minimum" => TryParseBudget(value, out var amount) && TryParseBudget(expected, out var minimum) && amount >= minimum,
            _ => false
        };
    }

    private static bool TryParseBudget(string? value, out decimal amount) =>
        decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount) && amount >= 0;

    private static string Normalize(string? value) => value?.Trim().ToLowerInvariant() ?? "";
    private static string NormalizePhone(string? value) =>
        string.Concat((value ?? "").Where(char.IsAsciiDigit));
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public sealed record PublishLeadOpsRequest(
        [StringLength(200), Required] string Name, Guid? WorkflowId, [Range(0, 10000)] int QualificationThreshold,
        [Required, MaxLength(50)] QualificationRule[] Qualification, [Required, MaxLength(50)] AssignmentRule[] Assignments, bool RequiresApproval = false, Guid? ApprovalAccountId = null, bool UseAiForAmbiguousLeads = false, bool UsePrivateOrchestration = false);
    public sealed record QualificationRule(
        [Required, StringLength(32)] string Field, [Required, StringLength(12)] string Operator, [StringLength(200)] string? Value,
        [Range(0, 200)] int Points, [Range(0, 10000)] int Priority);
    public sealed record AssignmentRule(
        Guid AccountId, [Range(0, 10000)] int? MinimumScore, [StringLength(100)] string? Service,
        [StringLength(100)] string? Region, [Range(0, 10000)] int Priority);

    public sealed record LeadInput(
        [Required, StringLength(200)] string Name, [EmailAddress, StringLength(320)] string? Email,
        [StringLength(50)] string? Phone, [StringLength(200)] string? Company, [StringLength(4000)] string? Message,
        [StringLength(100)] string? Region, [StringLength(100)] string? Service, [StringLength(100)] string? Urgency,
        [Range(typeof(decimal), "0", "1000000000")] decimal? Budget);

    public sealed record WorkflowView(Guid Id, string Name, string Status);
    public sealed record LeadView(Guid Id, string FullName, string? Email, string? CompanyName, string Source, string Status,
        int? QualificationScore, Guid? AssignedToUserId, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
    public sealed record IntakeView(Guid LeadId, Guid? ExecutionId, bool Duplicate);
    private sealed record IntakeReceipt(string Fingerprint, Guid LeadId);
}
