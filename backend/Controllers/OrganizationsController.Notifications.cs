using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Models.Automation;

namespace Virixa.Api.Controllers;

public sealed partial class OrganizationsController
{
    [HttpGet("{organizationId:guid}/notifications")]
    public async Task<IActionResult> ListNotifications(Guid organizationId, CancellationToken ct)
    {
        if (await GetRole(organizationId, ct) is null) return NotFound();
        var actor = UserId;
        var items = db.Set<Notification>().Where(row => row.OrganizationId == organizationId && row.UserId == actor);
        var unread = await items.CountAsync(row => !row.IsRead, ct);
        var recent = await items.OrderByDescending(row => row.CreatedAt).ThenBy(row => row.Id).Take(50)
            .Select(row => new { row.Id, row.Type, row.Message, row.CreatedAt, row.IsRead }).ToListAsync(ct);
        return Ok(new { unread, recent });
    }

    [HttpPut("{organizationId:guid}/notifications/{notificationId:guid}/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(Guid organizationId, Guid notificationId, CancellationToken ct)
    {
        if (await GetRole(organizationId, ct) is null) return NotFound();
        var actor = UserId;
        var item = await db.Set<Notification>().SingleOrDefaultAsync(row => row.OrganizationId == organizationId
            && row.UserId == actor && row.Id == notificationId, ct);
        if (item is null) return NotFound();
        if (!item.IsRead)
        {
            item.IsRead = true;
            await db.SaveChangesAsync(ct);
        }
        return NoContent();
    }
}
