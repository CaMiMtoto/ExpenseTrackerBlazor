using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ExpenseTrackerServerApp.Models;


namespace ExpenseTrackerServerApp.Data;

public static class SystemRoles
{
    public const string Admin = "Administrator";
    public const string Viewer = "Viewer";
}

public class Member : IdentityUser
{
    public bool Disabled { get; set; }
    [System.ComponentModel.DataAnnotations.MaxLength(100)]
    public string? DisplayName { get; set; }
    [System.ComponentModel.DataAnnotations.MaxLength(256)]
    public string? PendingEmail { get; set; }
    public string? EmailChangeHash { get; set; }
    public DateTimeOffset? EmailCodeSentAt { get; set; }
    public int EmailCodeFailures { get; set; }

    public void ClearEmailChange()
    {
        PendingEmail = EmailChangeHash = null;
        EmailCodeFailures = 0;
    }
}

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<Member>(options)
{
    public DbSet<ExpenseItem> Expenses => Set<ExpenseItem>();
    public DbSet<ExpenseCategory> Categories => Set<ExpenseCategory>();

    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<MonthlyBudget> Budgets => Set<MonthlyBudget>();
    public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();
    public DbSet<RecurringEntry> RecurringEntries => Set<RecurringEntry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<ExpenseItem>().HasOne(e => e.Attachment).WithOne()
            .HasForeignKey<Receipt>(r => r.ExpenseItemId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<MonthlyBudget>().HasIndex(b => new { b.Month, b.CategoryId }).IsUnique().HasFilter(null);
        model.Entity<MonthlyBudget>().HasOne(b => b.Category).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<RecurringEntry>().HasOne(r => r.Category).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<RecurringEntry>().Property(r => r.NextDue).IsConcurrencyToken();
        model.Entity<RecurringEntry>().HasIndex(r => r.NextDue);
        model.Entity<Member>().ToTable("Users", "dbo");
        model.Entity<IdentityRole>().ToTable("Roles", "dbo");
        model.Entity<IdentityUserRole<string>>().ToTable("UserRoles", "dbo");
        model.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims", "dbo");
        model.Entity<IdentityUserClaim<string>>().ToTable("UserClaims", "dbo");
        model.Entity<IdentityUserLogin<string>>().ToTable("UserLogins", "dbo");
        model.Entity<IdentityUserToken<string>>().ToTable("UserTokens", "dbo");
    }

    public async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        if ((await Database.GetPendingMigrationsAsync()).Any())
            throw new InvalidOperationException("Apply the pending EF migrations with dotnet ef database update.");

        if (!await Roles.AnyAsync() && !await Categories.AnyAsync())
        {
            var names = config.GetSection("Expenses:InitialCategories").Get<string[]>() ?? [];
            Categories.AddRange(names.Select(n => n.Trim()).Where(n => n.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase).Select(n => new ExpenseCategory { Name = n }));
            await SaveChangesAsync();
        }
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<Member>>();
        foreach (var name in new[] { SystemRoles.Admin, SystemRoles.Viewer })
            if (!await roles.RoleExistsAsync(name))
                Check(await roles.CreateAsync(new IdentityRole(name)));

        if (await Users.AnyAsync()) return;
        var email = config["Bootstrap:Email"]?.Trim();
        var password = config["Bootstrap:Password"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            services.GetRequiredService<ILogger<AppDbContext>>().LogWarning("Configure Bootstrap:Email and Bootstrap:Password to create the first administrator.");
            return;
        }
        await using var tx = await Database.BeginTransactionAsync();
        var user = new Member { Email = email, UserName = email };
        Check(await users.CreateAsync(user,password));
        Check(await users.AddToRoleAsync(user,SystemRoles.Admin));
        await tx.CommitAsync();
    }

    public static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new ArgumentException(string.Join(" ", result.Errors.Select(x => x.Description)));
    }
}





