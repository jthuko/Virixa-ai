using System.Data;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Controllers;
using Virixa.Api.Data;
using Virixa.Api.Models.Automation;
using Virixa.Api.Usage;

namespace Virixa.Api.Development;

internal static class LeadOpsTestEnvironment
{
    private const string Catalog = "VirixaAI_Validation";
    private const string PlanPrefix = "LeadOps UAT fixture ";
    private const string FixturePrefix = "virixa_fixture_leadops_uat_";
    private static readonly string[] Organizations =
        ["Summit Business Solutions", "Unpaid Business", "External Business", "Exhausted Allowance Business",
            "Expired Subscription Business", "AI Allowance Exhausted Business"];
    private static readonly string[] Accounts =
        ["owner", "admin", "sales", "approver", "unpaid", "external", "exhausted", "expired", "aiexhausted"];
    private static readonly int[] AccountOrganizations = [0, 0, 0, 0, 1, 2, 3, 4, 5];
    private static Guid FixtureId(int index) => new($"88bb02fd-c9aa-4c5f-bec7-{index:000000000000}");

    public static async Task Run(WebApplication app, string command, CancellationToken ct)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var options = new SqlConnectionStringBuilder(db.Database.GetConnectionString());
        if (!app.Environment.IsDevelopment() || !app.Configuration.GetValue<bool>("LeadOps:EnableValidationEntitlements")
            || options.InitialCatalog != Catalog || options.DataSource != "localhost" || !options.IntegratedSecurity
            || !string.IsNullOrEmpty(options.AttachDBFilename) || !string.IsNullOrEmpty(options.FailoverPartner))
            throw new InvalidOperationException("UAT requires Development and Windows authentication to localhost/VirixaAI_Validation.");

        await db.Database.OpenConnectionAsync(ct);
        if ((await db.Database.GetPendingMigrationsAsync(ct)).Any())
            throw new InvalidOperationException("Review and apply pending migrations before using the UAT catalog.");

        // A session lock covers provisioning across Identity, billing and normal LeadOps transactions.
        await db.Database.ExecuteSqlRawAsync("""
            IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected UAT catalog', 1;
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = 'Virixa:LeadOpsUAT',
                @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 15000;
            IF @result < 0 THROW 51001, 'UAT is busy', 1;
            """, ct);
        try
        {
            if (command == "check") return;
            var users = scope.ServiceProvider.GetRequiredService<UserManager<Account>>();
            if (command == "verify-rotation")
            {
                await VerifyRotation(scope.ServiceProvider, db, users, ct);
                return;
            }
            await CheckOwnership(db, users, ct);
            if (command == "benchmark")
            {
                await ProvisionBenchmark(scope.ServiceProvider, db, ct);
                return;
            }
            if (command is "reset" or "plan-reset")
            {
                var ids = Enumerable.Range(1, Organizations.Length).Select(FixtureId).ToArray();
                var count = await db.Set<Organization>().CountAsync(row => ids.Contains(row.Id), ct);
                Console.WriteLine($"Reset scope: {count} fixture organizations and their tenant data. Identity accounts and protected credentials are retained.");
                if (command == "reset") await Reset(db, ids, ct);
                return;
            }

            var passwords = JsonSerializer.Deserialize<Dictionary<string, string>>(await Console.In.ReadToEndAsync(ct))
                ?? throw new InvalidOperationException("Supply protected fixture credentials on standard input.");
            if (Accounts.Any(name => !passwords.TryGetValue(name, out var password) || string.IsNullOrWhiteSpace(password)))
                throw new InvalidOperationException("The fixture credential set is incomplete.");

            await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct))
            {
                for (var index = 0; index < Accounts.Length; index++)
                {
                    var name = Accounts[index];
                    var email = name + "@virixa.test";
                    var account = await users.FindByIdAsync(FixtureId(101 + index).ToString());
                    if (command == "rotate")
                    {
                        if (account is null) throw new InvalidOperationException("Initialize the fixture before rotating credentials.");
                        await RotateFixturePassword(users, account, passwords[name]);
                    }
                    else if (account is null)
                    {
                        Require(await users.CreateAsync(new Account { Id = FixtureId(101 + index), Email = email, UserName = email }, passwords[name]));
                    }
                    else if (!await users.CheckPasswordAsync(account, passwords[name]))
                    {
                        throw new InvalidOperationException("Stored credentials do not match Identity. Rotate explicitly.");
                    }
                }

                if (command == "initialize") await ProvisionOrganizations(db, ct);
                await transaction.CommitAsync(ct);
            }

            if (command == "initialize") await ProvisionWorkflows(scope.ServiceProvider, db, ct);
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("EXEC sys.sp_releaseapplock @Resource = 'Virixa:LeadOpsUAT', @LockOwner = 'Session';", CancellationToken.None);
            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task VerifyRotation(IServiceProvider services, AppDbContext db, UserManager<Account> users, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var signIn = services.GetRequiredService<SignInManager<Account>>();
        var email = $"rotation-{Guid.NewGuid():N}@virixa.test";
        var account = new Account { Id = Guid.NewGuid(), Email = email, UserName = email };
        var original = "Vx!9" + Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        var replacement = "Vx!9" + Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        Require(await users.CreateAsync(account, original));

        var organization = new Organization { Id = Guid.NewGuid(), Name = "Disposable rotation test", TimeZone = "UTC", Status = "Active" };
        db.Add(organization);
        db.Add(new OrganizationMember
        {
            Id = Guid.NewGuid(), OrganizationId = organization.Id, UserId = account.Id, Role = "Member", Status = "Active"
        });
        await db.SaveChangesAsync(ct);
        var originalSession = await signIn.CreateUserPrincipalAsync(account);
        if (await signIn.ValidateSecurityStampAsync(originalSession) is null)
            throw new InvalidOperationException("Original security stamp was rejected.");

        await RotateFixturePassword(users, account, replacement);
        if (await users.CheckPasswordAsync(account, original) || !await users.CheckPasswordAsync(account, replacement))
            throw new InvalidOperationException("Password rotation did not replace the old credential.");
        if (await signIn.ValidateSecurityStampAsync(originalSession) is not null
            || await signIn.ValidateSecurityStampAsync(await signIn.CreateUserPrincipalAsync(account)) is null)
            throw new InvalidOperationException("Password rotation did not change the active security stamp.");
        if (!await db.Set<OrganizationMember>().AnyAsync(row => row.OrganizationId == organization.Id
                && row.UserId == account.Id && row.Role == "Member" && row.Status == "Active", ct))
            throw new InvalidOperationException("Password rotation changed membership.");

        await transaction.RollbackAsync(ct);
        Console.WriteLine("Disposable rotation passed password checks, session stamp validation, membership preservation, and rollback.");
    }

    private static async Task RotateFixturePassword(UserManager<Account> users, Account account, string newPassword)
    {
        if (await users.CheckPasswordAsync(account, newPassword)) return;
        Require(await users.RemovePasswordAsync(account));
        Require(await users.AddPasswordAsync(account, newPassword));
    }


    private static async Task CheckOwnership(AppDbContext db, UserManager<Account> users, CancellationToken ct)
    {
        for (var index = 0; index < Organizations.Length; index++)
        {
            var id = FixtureId(index + 1);
            var name = Organizations[index];
            if (await db.Set<Organization>().AnyAsync(row => (row.Id == id && row.Name != name)
                    || (row.Name == name && row.Id != id), ct))
                throw new InvalidOperationException($"An organization conflicts with the fixture name {name}.");
        }

        for (var index = 0; index < Accounts.Length; index++)
        {
            var id = FixtureId(101 + index);
            var email = Accounts[index] + "@virixa.test";
            var named = await users.FindByEmailAsync(email);
            var numbered = await users.FindByIdAsync(id.ToString());
            if ((named is not null && named.Id != id) || (numbered is not null && numbered.Email != email))
                throw new InvalidOperationException("An existing Identity account conflicts with the UAT fixture.");
        }
    }

    private static async Task ProvisionOrganizations(AppDbContext db, CancellationToken ct)
    {
        for (var index = 0; index < Organizations.Length; index++)
        {
            var id = FixtureId(index + 1);
            if (!await db.Set<Organization>().AnyAsync(row => row.Id == id, ct))
                db.Add(new Organization { Id = id, Name = Organizations[index], TimeZone = "America/Chicago", Status = "Active" });
        }

        for (var index = 0; index < Accounts.Length; index++)
        {
            var organizationId = FixtureId(AccountOrganizations[index] + 1);
            var userId = FixtureId(101 + index);
            if (!await db.Set<OrganizationMember>().AnyAsync(row => row.OrganizationId == organizationId && row.UserId == userId, ct))
                db.Add(new OrganizationMember
                {
                    Id = Guid.NewGuid(), OrganizationId = organizationId, UserId = userId, Status = "Active",
                    Role = index switch { 1 => "Administrator", 2 or 3 => "Member", _ => "Owner" }
                });
        }

        foreach (var index in new[] { 1, 4, 5, 6 })
        {
            var organizationId = FixtureId(index);
            var key = FixturePrefix + index;
            if (await db.Set<OrganizationSubscription>().AnyAsync(row => row.OrganizationId == organizationId, ct))
                continue;

            var now = DateTimeOffset.UtcNow;
            var start = index == 5 ? now.AddDays(-31) : now.AddMinutes(-1);
            var end = start.AddDays(30);
            var plan = new AutomationPlan
            {
                Id = FixtureId(200 + index), Name = PlanPrefix + index, Currency = "USD", MonthlyPrice = 1,
                MonthlyWorkflowExecutions = index == 4 ? 1 : 1000, MonthlyAiCredits = index == 1 ? 100000 : 0,
                MaxActiveWorkflows = 5, MaxTeamMembers = 9, MaxIntegrations = 2, IsActive = true
            };
            var subscription = new OrganizationSubscription
            {
                Id = Guid.NewGuid(), OrganizationId = organizationId, AutomationPlanId = plan.Id, Status = "Active",
                CurrentPeriodStart = start, CurrentPeriodEnd = end, StripeSubscriptionId = key
            };
            var period = new BillingPeriod
            {
                Id = Guid.NewGuid(), OrganizationId = organizationId, OrganizationSubscriptionId = subscription.Id,
                StartsAt = start, EndsAt = end
            };
            db.AddRange(plan, subscription, period, new OrganizationPayment
            {
                Id = Guid.NewGuid(), OrganizationId = organizationId, OrganizationSubscriptionId = subscription.Id,
                Amount = plan.MonthlyPrice, Currency = plan.Currency, Status = "Succeeded", StripePaymentId = key, CreatedAt = start
            });
            if (plan.MonthlyAiCredits > 0)
            {
                db.AddRange(new CreditGrant
                {
                    Id = Guid.NewGuid(), OrganizationId = organizationId, BillingPeriodId = period.Id,
                    Granted = plan.MonthlyAiCredits, Available = plan.MonthlyAiCredits, ExpiresAt = end
                }, new OrganizationCreditTransaction
                {
                    Id = Guid.NewGuid(), OrganizationId = organizationId, BillingPeriodId = period.Id,
                    Amount = plan.MonthlyAiCredits, TransactionType = "Grant", Source = "DevelopmentFixture",
                    ReferenceId = key, IdempotencyKey = key, ExpiresAt = end
                });
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task ProvisionWorkflows(IServiceProvider services, AppDbContext db, CancellationToken ct)
    {
        var controller = ActivatorUtilities.CreateInstance<OrganizationsController>(services);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } };

        async Task<Guid> Publish(int tenant, int actor, string name, bool approval = false, bool useAi = false, bool orchestration = false)
        {
            var organizationId = FixtureId(tenant);
            var originals = await db.Set<WorkflowVersion>().Where(row => row.OrganizationId == organizationId && row.VersionNumber == 1)
                .Select(row => new { row.WorkflowId, row.ConfigurationJson }).ToListAsync(ct);
            var existing = originals.Where(row => JsonSerializer.Deserialize<OrganizationsController.PublishLeadOpsRequest>(row.ConfigurationJson)?.Name == name)
                .Select(row => (Guid?)row.WorkflowId).SingleOrDefault();
            if (existing.HasValue)
            {
                var versions = await db.Set<WorkflowVersion>().Where(row => row.OrganizationId == organizationId && row.WorkflowId == existing)
                    .Select(row => row.ConfigurationJson).ToListAsync(ct);
                if (!approval || versions.Count != 1 ||
                    JsonSerializer.Deserialize<OrganizationsController.PublishLeadOpsRequest>(versions[0])?.RequiresApproval != false)
                    return existing.Value;
            }
            SetActor(actor);
            var result = await controller.PublishLeadOpsWorkflow(organizationId, new(name, existing, 10,
                [new("emailDomain", "equals", "summit.example.test", 20, 1)],
                [new(FixtureId(tenant == 1 ? 103 : actor), 10, null, null, 1)], approval,
                approval ? FixtureId(104) : null, useAi, orchestration), ct);
            return RequireValue(result, "publish").Id;
        }

        void SetActor(int actor) => controller.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, FixtureId(actor).ToString())], "LeadOpsLocalUat"));

        async Task Seed(int tenant, int actor, Guid workflow, int index, bool approval = false)
        {
            SetActor(actor);
            var label = approval ? "approval" : "lead";
            var result = await controller.SubmitLead(FixtureId(tenant), workflow,
                new($"Synthetic inquiry {index:00}", $"{label}-{index:00}@summit.example.test", null, "Synthetic customer",
                    "Request for a discovery call.", "Central", "Consulting", null, null), approval ? $"uat-seed-approval-{index:00}" : $"uat-seed-{index:00}", ct);
            RequireValue(result, "submit");
            db.ChangeTracker.Clear();
        }

        db.ChangeTracker.Clear();
        var qualification = await Publish(1, 101, "UAT / Deterministic qualification");
        await Publish(1, 101, "UAT / Signed webhook and website intake");
        var approval = await Publish(1, 101, "UAT / Human approval", approval: true);
        for (var index = 1; index <= 50; index++)
            await Seed(1, 101, index <= 45 ? qualification : approval, index, approval: index > 45);

        var approvalJson = await db.Set<WorkflowVersion>().Where(row => row.OrganizationId == FixtureId(1) && row.WorkflowId == approval)
            .OrderByDescending(row => row.VersionNumber).Select(row => row.ConfigurationJson).FirstAsync(ct);
        if (JsonSerializer.Deserialize<OrganizationsController.PublishLeadOpsRequest>(approvalJson)?.RequiresApproval == true)
        {
            var summit = FixtureId(1);
            var cutoff = DateTimeOffset.UtcNow.AddHours(-24);
            var actionable = await (from request in db.Set<ApprovalRequest>()
                join execution in db.Set<WorkflowExecution>() on new { request.OrganizationId, ExecutionId = request.WorkflowExecutionId }
                    equals new { execution.OrganizationId, ExecutionId = execution.Id }
                where request.OrganizationId == summit && execution.WorkflowId == approval
                    && request.Status == "Pending" && request.RequestedAt > cutoff
                select request.Id).CountAsync(ct);
            if (actionable < 5)
            {
                var usedSamples = await db.Set<Lead>().CountAsync(row => row.OrganizationId == summit && row.Email != null
                    && row.Email.StartsWith("approval-") && row.Email.EndsWith("@summit.example.test"), ct);
                for (var index = 0; index < 5 - actionable; index++)
                    await Seed(1, 101, approval, 46 + usedSamples + index, approval: true);
                Console.WriteLine($"Added {5 - actionable} fresh sample inquiries for human approval.");
            }
        }

        var exhausted = await Publish(4, 107, "UAT / Exhaust workflow allowance");
        await Seed(4, 107, exhausted, 1);
        await Publish(6, 109, "UAT / Deterministic with zero AI allowance");
        if (services.GetService<ILeadOpsAiSimulator>() is not null)
        {
            await Publish(1, 101, "UAT / AI-assisted lead qualification", useAi: true);
            await Publish(6, 109, "UAT / AI allowance admission", useAi: true);
        }
        if (LeadOpsOrchestration.Configured(services.GetRequiredService<IConfiguration>()))
            await Publish(1, 101, "UAT / Private n8n orchestration", approval: true, orchestration: true);
        Console.WriteLine("Six organizations, nine Identity accounts and supported LeadOps fixtures initialized.");
    }

    private static async Task ProvisionBenchmark(IServiceProvider services, AppDbContext db, CancellationToken ct)
    {
        var controller = ActivatorUtilities.CreateInstance<OrganizationsController>(services);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { RequestServices = services }
        };
        var now = DateTimeOffset.UtcNow;
        foreach (var (index, account) in new[] { (11, 101), (12, 106) })
        {
            var organizationId = FixtureId(index);
            var name = $"UAT benchmark {index}";
            var actor = FixtureId(account);
            if (await db.Set<Organization>().AnyAsync(row => (row.Id == organizationId && row.Name != name)
                || (row.Name == name && row.Id != organizationId), ct))
                throw new InvalidOperationException("An existing organization conflicts with the benchmark fixture.");
            await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct))
            {
                if (!await db.Set<Organization>().AnyAsync(row => row.Id == organizationId, ct))
                {
                    db.Add(new Organization { Id = organizationId, Name = name, TimeZone = "UTC", Status = "Active" });
                    db.Add(new OrganizationMember { Id = Guid.NewGuid(), OrganizationId = organizationId, UserId = actor,
                        Status = "Active", Role = "Owner" });
                    var plan = new AutomationPlan
                    {
                        Id = FixtureId(200 + index), Name = PlanPrefix + index, Currency = "USD", MonthlyPrice = 1,
                        MonthlyWorkflowExecutions = 1000, MaxActiveWorkflows = 2, MaxTeamMembers = 1, IsActive = true
                    };
                    var key = FixturePrefix + index;
                    var start = now.AddMinutes(-1);
                    var end = start.AddDays(30);
                    var sub = new OrganizationSubscription
                    {
                        Id = Guid.NewGuid(), OrganizationId = organizationId, AutomationPlanId = plan.Id, Status = "Active",
                        CurrentPeriodStart = start, CurrentPeriodEnd = end, StripeSubscriptionId = key
                    };
                    db.AddRange(plan, sub, new BillingPeriod
                    {
                        Id = Guid.NewGuid(), OrganizationId = organizationId, OrganizationSubscriptionId = sub.Id, StartsAt = start, EndsAt = end
                    }, new OrganizationPayment
                    {
                        Id = Guid.NewGuid(), OrganizationId = organizationId, OrganizationSubscriptionId = sub.Id, Currency = "USD",
                        Amount = 1, Status = "Succeeded", StripePaymentId = key, CreatedAt = start
                    });
                    await db.SaveChangesAsync(ct);
                }
                await transaction.CommitAsync(ct);
            }
            if (await db.Set<Workflow>().AnyAsync(row => row.OrganizationId == organizationId && row.Name == "Synthetic benchmark", ct)) continue;
            controller.HttpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, actor.ToString())], "LeadOpsLocalBenchmark"));
            RequireValue(await controller.PublishLeadOpsWorkflow(organizationId, new("Synthetic benchmark", null, 10,
                [new("emailDomain", "equals", "benchmark.example.test", 20, 1)],
                [new(actor, 10, null, null, 1)]), ct), "publish benchmark workflow");
        }
        Console.WriteLine("Two isolated synthetic benchmark tenants are ready.");
    }

    private static async Task Reset(AppDbContext db, Guid[] ids, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        foreach (var id in ids)
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DELETE FROM dbo.OutboxMessages WHERE OrganizationId = {id};
                DELETE FROM dbo.Notifications WHERE OrganizationId = {id};
                DELETE FROM dbo.LeadActivities WHERE OrganizationId = {id};
                DELETE FROM dbo.Leads WHERE OrganizationId = {id};
                DELETE FROM dbo.LeadQualificationRules WHERE OrganizationId = {id};
                DELETE FROM dbo.ApprovalRequests WHERE OrganizationId = {id};
                DELETE FROM dbo.AiUsageLogs WHERE OrganizationId = {id};
                DELETE FROM dbo.WorkflowStepExecutions WHERE OrganizationId = {id};
                DELETE FROM dbo.ReservationAllocations WHERE OrganizationId = {id};
                DELETE FROM dbo.UsageReservations WHERE OrganizationId = {id};
                DELETE FROM dbo.WorkflowExecutions WHERE OrganizationId = {id};
                DELETE FROM dbo.WorkflowSteps WHERE OrganizationId = {id};
                DELETE FROM dbo.WorkflowTriggers WHERE OrganizationId = {id};
                DELETE FROM dbo.WorkflowVersions WHERE OrganizationId = {id};
                DELETE FROM dbo.Workflows WHERE OrganizationId = {id};
                DELETE FROM dbo.UsageCounters WHERE OrganizationId = {id};
                DELETE FROM dbo.CreditGrants WHERE OrganizationId = {id};
                DELETE FROM dbo.OrganizationCreditTransactions WHERE OrganizationId = {id};
                DELETE FROM dbo.OrganizationPayments WHERE OrganizationId = {id};
                DELETE FROM dbo.BillingPeriods WHERE OrganizationId = {id};
                DELETE FROM dbo.OrganizationSubscriptions WHERE OrganizationId = {id};
                DELETE FROM dbo.IntegrationConnections WHERE OrganizationId = {id};
                DELETE FROM dbo.WebhookEvents WHERE OrganizationId = {id};
                DELETE FROM dbo.AuditLogs WHERE OrganizationId = {id};
                DELETE FROM dbo.OrganizationMembers WHERE OrganizationId = {id};
                DELETE FROM dbo.Organizations WHERE Id = {id};
                """, ct);

        var planIds = new[] { FixtureId(201), FixtureId(204), FixtureId(205), FixtureId(206) };
        await db.Set<AutomationPlan>().Where(plan => planIds.Contains(plan.Id) && plan.Name.StartsWith(PlanPrefix))
            .ExecuteDeleteAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static void Require(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("Fixture Identity operation failed: " + string.Join(", ", result.Errors.Select(error => error.Code)));
    }

    private static T RequireValue<T>(ActionResult<T> result, string operation) where T : class =>
        result.Value ?? throw new InvalidOperationException($"UAT could not {operation}: {(result.Result as IStatusCodeActionResult)?.StatusCode}.");
}




