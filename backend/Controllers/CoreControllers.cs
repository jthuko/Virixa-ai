using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Data;
using Virixa.Api.Models;

namespace Virixa.Api.Controllers;

[NonController]
[ApiController]
[Route("[controller]")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _context;

    public UsersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<User>>> GetUsers()
    {
        return await _context.Users.AsNoTracking().ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<User>> GetUser(int id)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpPost]
    public async Task<ActionResult<User>> CreateUser(User user)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        user.CreatedAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateUser(int id, User user)
    {
        if (id != user.Id)
        {
            return BadRequest();
        }

        user.UpdatedAt = DateTime.UtcNow;
        _context.Entry(user).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}

[NonController]
[ApiController]
[Route("[controller]")]
public class SubscriptionPlansController : ControllerBase
{
    private readonly AppDbContext _context;

    public SubscriptionPlansController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<SubscriptionPlan>>> GetSubscriptionPlans()
    {
        return await _context.SubscriptionPlans.AsNoTracking().ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SubscriptionPlan>> GetSubscriptionPlan(int id)
    {
        var plan = await _context.SubscriptionPlans.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return plan is null ? NotFound() : Ok(plan);
    }

    [HttpPost]
    public async Task<ActionResult<SubscriptionPlan>> CreateSubscriptionPlan(SubscriptionPlan plan)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        plan.CreatedAt = DateTime.UtcNow;
        _context.SubscriptionPlans.Add(plan);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetSubscriptionPlan), new { id = plan.Id }, plan);
    }
}

[NonController]
[ApiController]
[Route("[controller]")]
public class ProjectsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ProjectsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Project>>> GetProjects()
    {
        return await _context.Projects.AsNoTracking().ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Project>> GetProject(int id)
    {
        var project = await _context.Projects.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return project is null ? NotFound() : Ok(project);
    }

    [HttpPost]
    public async Task<ActionResult<Project>> CreateProject(Project project)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        project.CreatedAt = DateTime.UtcNow;
        project.UpdatedAt = DateTime.UtcNow;
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetProject), new { id = project.Id }, project);
    }
}

[NonController]
[ApiController]
[Route("[controller]")]
public class SocialAccountsController : ControllerBase
{
    private readonly AppDbContext _context;

    public SocialAccountsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<SocialAccount>>> GetSocialAccounts()
    {
        return await _context.SocialAccounts.AsNoTracking().ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SocialAccount>> GetSocialAccount(int id)
    {
        var account = await _context.SocialAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return account is null ? NotFound() : Ok(account);
    }

    [HttpPost]
    public async Task<ActionResult<SocialAccount>> CreateSocialAccount(SocialAccount account)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        account.CreatedAt = DateTime.UtcNow;
        account.UpdatedAt = DateTime.UtcNow;
        _context.SocialAccounts.Add(account);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetSocialAccount), new { id = account.Id }, account);
    }
}

[NonController]
[ApiController]
[Route("[controller]")]
public class CreditTransactionsController : ControllerBase
{
    private readonly AppDbContext _context;

    public CreditTransactionsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CreditTransaction>>> GetCreditTransactions()
    {
        return await _context.CreditTransactions.AsNoTracking().ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CreditTransaction>> GetCreditTransaction(int id)
    {
        var transaction = await _context.CreditTransactions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return transaction is null ? NotFound() : Ok(transaction);
    }

    [HttpPost]
    public async Task<ActionResult<CreditTransaction>> CreateCreditTransaction(CreditTransaction transaction)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        transaction.CreatedAt = DateTime.UtcNow;
        _context.CreditTransactions.Add(transaction);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetCreditTransaction), new { id = transaction.Id }, transaction);
    }
}

[NonController]
[ApiController]
[Route("[controller]")]
public class VideoJobsController : ControllerBase
{
    private readonly AppDbContext _context;

    public VideoJobsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<VideoJob>>> GetVideoJobs()
    {
        return await _context.VideoJobs.AsNoTracking().ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VideoJob>> GetVideoJob(int id)
    {
        var videoJob = await _context.VideoJobs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return videoJob is null ? NotFound() : Ok(videoJob);
    }

    [HttpPost]
    public async Task<ActionResult<VideoJob>> CreateVideoJob(VideoJob videoJob)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        videoJob.CreatedAt = DateTime.UtcNow;
        videoJob.UpdatedAt = DateTime.UtcNow;
        _context.VideoJobs.Add(videoJob);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetVideoJob), new { id = videoJob.Id }, videoJob);
    }
}

[NonController]
[ApiController]
[Route("[controller]")]
public class GeneratedVideosController : ControllerBase
{
    private readonly AppDbContext _context;

    public GeneratedVideosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GeneratedVideo>>> GetGeneratedVideos()
    {
        return await _context.GeneratedVideos.AsNoTracking().ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GeneratedVideo>> GetGeneratedVideo(int id)
    {
        var generatedVideo = await _context.GeneratedVideos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return generatedVideo is null ? NotFound() : Ok(generatedVideo);
    }

    [HttpPost]
    public async Task<ActionResult<GeneratedVideo>> CreateGeneratedVideo(GeneratedVideo generatedVideo)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        generatedVideo.CreatedAt = DateTime.UtcNow;
        _context.GeneratedVideos.Add(generatedVideo);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetGeneratedVideo), new { id = generatedVideo.Id }, generatedVideo);
    }
}

[NonController]
[ApiController]
[Route("[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly AppDbContext _context;

    public PaymentsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Payment>>> GetPayments()
    {
        return await _context.Payments.AsNoTracking().ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Payment>> GetPayment(int id)
    {
        var payment = await _context.Payments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return payment is null ? NotFound() : Ok(payment);
    }

    [HttpPost]
    public async Task<ActionResult<Payment>> CreatePayment(Payment payment)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        payment.CreatedAt = DateTime.UtcNow;
        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetPayment), new { id = payment.Id }, payment);
    }
}
