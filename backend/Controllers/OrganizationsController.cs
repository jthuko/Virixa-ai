using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Data;
using Virixa.Api.Models.Automation;
using Virixa.Api.Usage;

namespace Virixa.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/organizations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed partial class OrganizationsController : ControllerBase
{
    private readonly AppDbContext db;
    private readonly UserManager<Account> users;
    private readonly UsageAccounting usage;

    private readonly PaidEntitlements entitlements;
    private readonly IConfiguration settings;
    private readonly ILeadOpsAiSimulator? ai;
    private readonly LeadOpsAdmissionThrottle admission;

    public OrganizationsController(AppDbContext db, UserManager<Account> users, PaidEntitlements entitlements, UsageAccounting usage, IConfiguration settings, IServiceProvider services)
    {
        this.db = db;
        this.users = users;
        this.usage = usage;
        this.entitlements = entitlements;
        this.settings = settings;
        ai = services.GetService<ILeadOpsAiSimulator>();
        admission = services.GetRequiredService<LeadOpsAdmissionThrottle>();
    }

    private const string Active = "Active";
    private const string Owner = "Owner";
    private const string Administrator = "Administrator";
    private const string Member = "Member";

    private Guid UserId => Guid.Parse(users.GetUserId(User)!);
    private DbSet<Organization> Organizations => db.Set<Organization>();
    private DbSet<OrganizationMember> Memberships => db.Set<OrganizationMember>();

    private IQueryable<OrganizationView> AccessibleOrganizations(Guid? organizationId = null)
    {
        var userId = UserId;
        return from membership in Memberships
               join organization in Organizations on membership.OrganizationId equals organization.Id
               where membership.UserId == userId && membership.Status == Active && organization.Status == Active
                     && (organizationId == null || organization.Id == organizationId)
               orderby organization.Name, organization.Id
               select new OrganizationView(organization.Id, organization.Name, membership.Role);
    }

    [HttpGet]
    public async Task<ActionResult<List<OrganizationView>>> List(CancellationToken cancellationToken) =>
        await AccessibleOrganizations().ToListAsync(cancellationToken);

    [HttpGet("{organizationId:guid}")]
    public async Task<ActionResult<OrganizationView>> Get(Guid organizationId, CancellationToken cancellationToken)
    {
        var organization = await AccessibleOrganizations(organizationId).SingleOrDefaultAsync(cancellationToken);
        return organization is null ? NotFound() : organization;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<OrganizationView>> Create(CreateOrganization request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (name.Length == 0) return BadRequest();

        string timeZone;
        try { timeZone = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZone ?? "UTC").Id; }
        catch (Exception error) when (error is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return BadRequest("Provide a supported time zone.");
        }

        var organization = new Organization
        {
            Id = Guid.NewGuid(), Name = name, TimeZone = timeZone, Industry = request.Industry?.Trim(), Status = Active
        };
        Organizations.Add(organization);
        Memberships.Add(new OrganizationMember
        {
            OrganizationId = organization.Id, UserId = UserId, Status = Active, Role = Owner
        });
        RecordAudit(organization.Id, organization.Id, "OrganizationCreated", nameof(Organization));
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(Get), new { organizationId = organization.Id },
            new OrganizationView(organization.Id, organization.Name, Owner));
    }


    [HttpGet("{organizationId:guid}/usage")]
    public async Task<ActionResult<UsageView>> GetUsage(Guid organizationId, CancellationToken cancellationToken)
    {
        if (await GetRole(organizationId, cancellationToken) is null) return NotFound();

        var now = DateTimeOffset.UtcNow;
        var paidPeriod = await entitlements.FindCurrent(organizationId, now, cancellationToken);
        if (paidPeriod is null) return new UsageView(false, null, null, 0, 0, 0, 0, 0);

        var counter = await db.Set<UsageCounter>().SingleOrDefaultAsync(
            item => item.OrganizationId == organizationId && item.BillingPeriodId == paidPeriod.Id
                && item.Metric == UsageAccounting.WorkflowMetric, cancellationToken);
        var creditCounter = await db.Set<UsageCounter>().SingleOrDefaultAsync(
            item => item.OrganizationId == organizationId && item.BillingPeriodId == paidPeriod.Id
                && item.Metric == UsageAccounting.CreditMetric, cancellationToken);
        var remainingCredits = Math.Max(0, paidPeriod.MonthlyAiCredits - (creditCounter?.Consumed ?? 0) - (creditCounter?.Reserved ?? 0));
        var availableCredits = await db.Set<CreditGrant>()
            .Where(grant => grant.OrganizationId == organizationId && grant.BillingPeriodId == paidPeriod.Id
                && grant.ExpiresAt > now)
            .SumAsync(grant => grant.Available, cancellationToken);
        return new UsageView(true, paidPeriod.StartsAt, paidPeriod.EndsAt, paidPeriod.MonthlyWorkflowExecutions,
            counter?.Consumed ?? 0, counter?.Reserved ?? 0, paidPeriod.MonthlyAiCredits,
            Math.Min(remainingCredits, availableCredits), paidPeriod.IsValidationFixture);
    }

    [HttpGet("{organizationId:guid}/members")]
    public async Task<ActionResult<List<MemberView>>> ListMembers(Guid organizationId, CancellationToken cancellationToken)
    {
        var role = await GetRole(organizationId, cancellationToken);
        if (role is null) return NotFound();
        if (role is not (Owner or Administrator)) return Forbid();

        return await (from member in Memberships
            join account in db.Set<Account>() on member.UserId equals account.Id
            where member.OrganizationId == organizationId && member.Status == Active
            orderby member.Role, account.Email
            select new MemberView(member.UserId, member.Role, account.Email))
            .ToListAsync(cancellationToken);
    }

    [HttpPut("{organizationId:guid}/members")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> SetMemberByEmail(Guid organizationId, MemberEmailRole request, CancellationToken cancellationToken) =>
        request.Role is Administrator or Member
            ? ChangeMembership(organizationId, null, request.Role, cancellationToken, request.Email.Trim())
            : Task.FromResult<IActionResult>(BadRequest());

    [HttpPut("{organizationId:guid}/members/{accountId:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetMember(Guid organizationId, Guid accountId, MemberRole request, CancellationToken cancellationToken)
    {
        if (request.Role is not (Administrator or Member)) return BadRequest();
        return await ChangeMembership(organizationId, accountId, request.Role, cancellationToken);
    }

    [HttpDelete("{organizationId:guid}/members/{accountId:guid}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> RemoveMember(Guid organizationId, Guid accountId, CancellationToken cancellationToken) =>
        ChangeMembership(organizationId, accountId, null, cancellationToken);

    private async Task<string?> GetRole(Guid organizationId, CancellationToken cancellationToken) =>
        (await AccessibleOrganizations(organizationId).SingleOrDefaultAsync(cancellationToken))?.Role;

    private async Task<IActionResult> ChangeMembership(Guid organizationId, Guid? requestedAccountId, string? role,
        CancellationToken cancellationToken, string? email = null)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var actorRole = await GetRole(organizationId, cancellationToken);
        if (actorRole is null) return NotFound();
        if (actorRole is not (Owner or Administrator)) return Forbid();

        if (email is not null)
            requestedAccountId = (await users.FindByEmailAsync(email))?.Id;
        if (requestedAccountId is not Guid accountId) return NotFound();

        var existing = await Memberships.SingleOrDefaultAsync(
            x => x.OrganizationId == organizationId && x.UserId == accountId, cancellationToken);
        if (existing?.Role == Owner || (actorRole == Administrator && (role == Administrator || existing?.Role == Administrator)))
            return Forbid();

        if (role is null)
        {
            if (existing is null || existing.Status != Active) return NoContent();
            existing.Status = "Removed";
        }
        else if (existing is null)
        {
            if (!await db.Set<Account>().AnyAsync(x => x.Id == accountId, cancellationToken))
                return NotFound();

            Memberships.Add(new OrganizationMember
            {
                OrganizationId = organizationId, UserId = accountId, Role = role, Status = Active
            });
        }
        else
        {
            if (existing.Role == role && existing.Status == Active) return NoContent();
            existing.Role = role;
            existing.Status = Active;
        }

        RecordAudit(organizationId, accountId, role is null ? "MemberRemoved" : "MemberRoleSet", nameof(OrganizationMember));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private void RecordAudit(Guid organizationId, Guid entityId, string action, string type) =>
        db.Set<AuditLog>().Add(new AuditLog
        {
            OrganizationId = organizationId, UserId = UserId, EntityId = entityId,
            Action = action, EntityType = type, CorrelationId = Guid.NewGuid()
        });

    public sealed record CreateOrganization([Required, StringLength(200)] string Name, [StringLength(100)] string? TimeZone = null, [StringLength(200)] string? Industry = null);
    public sealed record MemberRole([Required] string Role);
    public sealed record OrganizationView(Guid Id, string Name, string Role);
    public sealed record MemberEmailRole([Required, EmailAddress, StringLength(256)] string Email, [Required] string Role);
    public sealed record MemberView(Guid AccountId, string Role, string? Email);
    public sealed record UsageView(bool HasPaidEntitlement, DateTimeOffset? PeriodStart, DateTimeOffset? PeriodEnd,
        int WorkflowAllowance, decimal WorkflowsConsumed, decimal WorkflowsReserved, decimal AiCreditAllowance,
        decimal AiCreditsAvailable, bool IsSimulation = false);
}
