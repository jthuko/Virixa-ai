using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Virixa.Api.Models.Automation;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Models;

namespace Virixa.Api.Data;

public class AppDbContext : IdentityDbContext<Account, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public new DbSet<User> Users => Set<User>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<UserSubscription> UserSubscriptions => Set<UserSubscription>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<SocialAccount> SocialAccounts => Set<SocialAccount>();
    public DbSet<CreditTransaction> CreditTransactions => Set<CreditTransaction>();
    public DbSet<VideoJob> VideoJobs => Set<VideoJob>();
    public DbSet<GeneratedVideo> GeneratedVideos => Set<GeneratedVideo>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        AutomationModel.Configure(modelBuilder);

        modelBuilder.Entity<CreditTransaction>().Property(x => x.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<Payment>().Property(x => x.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<SubscriptionPlan>().Property(x => x.MonthlyPrice).HasPrecision(18, 2);

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<UserSubscription>()
            .HasIndex(us => us.UserId);

        modelBuilder.Entity<UserSubscription>()
            .HasIndex(us => us.Status);

        modelBuilder.Entity<Project>()
            .HasIndex(p => p.UserId);

        modelBuilder.Entity<Project>()
            .HasIndex(p => p.Status);

        modelBuilder.Entity<SocialAccount>()
            .HasIndex(sa => sa.UserId);

        modelBuilder.Entity<CreditTransaction>()
            .HasIndex(ct => ct.UserId);

        modelBuilder.Entity<VideoJob>()
            .HasIndex(vj => vj.ProjectId);

        modelBuilder.Entity<VideoJob>()
            .HasIndex(vj => vj.Status);

        modelBuilder.Entity<GeneratedVideo>()
            .HasIndex(gv => gv.VideoJobId);

        modelBuilder.Entity<Payment>()
            .HasIndex(p => p.UserId);

        modelBuilder.Entity<Payment>()
            .HasIndex(p => p.Status);

        modelBuilder.Entity<UserSubscription>()
            .HasOne(us => us.User)
            .WithMany(u => u.UserSubscriptions)
            .HasForeignKey(us => us.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserSubscription>()
            .HasOne(us => us.SubscriptionPlan)
            .WithMany(sp => sp.UserSubscriptions)
            .HasForeignKey(us => us.SubscriptionPlanId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Project>()
            .HasOne(p => p.User)
            .WithMany(u => u.Projects)
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SocialAccount>()
            .HasOne(sa => sa.User)
            .WithMany(u => u.SocialAccounts)
            .HasForeignKey(sa => sa.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CreditTransaction>()
            .HasOne(ct => ct.User)
            .WithMany(u => u.CreditTransactions)
            .HasForeignKey(ct => ct.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<VideoJob>()
            .HasOne(vj => vj.Project)
            .WithMany(p => p.VideoJobs)
            .HasForeignKey(vj => vj.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<GeneratedVideo>()
            .HasOne(gv => gv.VideoJob)
            .WithMany(vj => vj.GeneratedVideos)
            .HasForeignKey(gv => gv.VideoJobId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Payment>()
            .HasOne(p => p.User)
            .WithMany(u => u.Payments)
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SubscriptionPlan>().HasData(
            new SubscriptionPlan
            {
                Id = 1,
                Name = "Starter",
                MonthlyPrice = 29m,
                MonthlyCredits = 30,
                MaxSocialAccounts = 1,
                MaxVideosPerDay = 1,
                IsActive = true,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new SubscriptionPlan
            {
                Id = 2,
                Name = "Growth",
                MonthlyPrice = 79m,
                MonthlyCredits = 120,
                MaxSocialAccounts = 3,
                MaxVideosPerDay = 3,
                IsActive = true,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new SubscriptionPlan
            {
                Id = 3,
                Name = "Pro",
                MonthlyPrice = 149m,
                MonthlyCredits = 300,
                MaxSocialAccounts = 5,
                MaxVideosPerDay = 5,
                IsActive = true,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
    }
}
