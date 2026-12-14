using ExpenseTrackerServerApp.Data;
using ExpenseTrackerServerApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTrackerServerApp.Services;

public record BudgetLine(MonthlyBudget Plan, decimal Spent)
{
    public string Name => Plan.Category?.Name ?? "All expenses";
    public bool Alert => Spent * 100 >= Plan.AlertPercent * Plan.Limit;
    public string State => Spent > Plan.Limit ? "Over limit" : Spent == Plan.Limit ? "Limit reached" :
        Alert ? "Approaching limit" : "Within budget";
}

public class PlanningService(IDbContextFactory<AppDbContext> factory, Access access)
{
    public async Task<List<BudgetLine>> BudgetsAsync(DateOnly month)
    {
        await access.RequireAsync();
        var first = new DateOnly(month.Year,month.Month,1);
        var end = first.AddMonths(1);
        await using var db = await factory.CreateDbContextAsync();
        var plans = await db.Budgets.AsNoTracking().Include(x => x.Category)
            .Where(x => x.Month == first).OrderBy(x => x.Category!.Name).ToListAsync();
        var spending = await db.Transactions.Where(e => e.Kind == TransactionKind.Expense &&
            e.Status != TransactionStatus.Rejected && e.Date >= first && e.Date < end)
            .GroupBy(e => e.CategoryId).Select(g => new { Id = g.Key, Total = g.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.Id, x => x.Total);
        return plans.Select(p => new BudgetLine(p,p.CategoryId is int id ?
            spending.GetValueOrDefault(id) : spending.Values.Sum())).ToList();
    }

    public async Task SaveBudgetAsync(MonthlyBudget input)
    {
        await access.RequireAsync(Access.Transactions);
        await using var db = await factory.CreateDbContextAsync();
        CheckMoney(input.Limit);
        var month = new DateOnly(input.Month.Year,input.Month.Month,1);
        if (await db.Budgets.AnyAsync(b => b.Month == month && b.CategoryId == input.CategoryId && b.Id != input.Id))
            throw new ArgumentException("This month already has that budget. Edit the existing limit.");
        var plan = input.Id == 0 ? db.Budgets.Add(new MonthlyBudget()).Entity :
            await db.Budgets.FindAsync(input.Id) ?? throw Missing();
        if (input.CategoryId is int category && category != plan.CategoryId)
            await CheckCategory(db,category);
        plan.Month = month;
        plan.CategoryId = input.CategoryId;
        plan.Limit = input.Limit;
        plan.AlertPercent = input.AlertPercent;
        await db.SaveChangesAsync();
    }

    public async Task<List<SavingsGoal>> GoalsAsync()
    {
        await access.RequireAsync();
        await using var db = await factory.CreateDbContextAsync();
        return await db.SavingsGoals.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
    }

    public async Task SaveGoalAsync(SavingsGoal goal)
    {
        await access.RequireAsync(Access.Transactions);
        CheckMoney(goal.Target);
        if (goal.Saved != 0) CheckMoney(goal.Saved);
        await using var db = await factory.CreateDbContextAsync();
        goal.Name = goal.Name.Trim();
        if (goal.Id == 0) db.SavingsGoals.Add(goal);
        else db.SavingsGoals.Update(goal);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { throw Missing(); }
    }

    public async Task ContributeAsync(int id, decimal amount)
    {
        await access.RequireAsync(Access.Transactions);
        CheckMoney(amount);
        await using var db = await factory.CreateDbContextAsync();
        var count = await db.SavingsGoals.Where(g => g.Id == id && g.Saved + amount <= 1_000_000_000m)
            .ExecuteUpdateAsync(s => s.SetProperty(g => g.Saved, g => g.Saved + amount));
        if (count == 0) throw new ArgumentException("Check the goal and contribution amount.");
    }

    public async Task<List<RecurringEntry>> SchedulesAsync()
    {
        await access.RequireAsync();
        await using var db = await factory.CreateDbContextAsync();
        return await db.RecurringEntries.AsNoTracking().Include(x => x.Category)
            .OrderByDescending(x => x.Active).ThenBy(x => x.NextDue).ToListAsync();
    }

    public async Task SaveScheduleAsync(RecurringEntry input, bool notify)
    {
        var user = await access.RequireAsync(Access.Transactions);
        CheckMoney(input.Amount);
        await using var db = await factory.CreateDbContextAsync();
        var row = input.Id == 0 ? db.RecurringEntries.Add(new RecurringEntry()).Entity :
            await db.RecurringEntries.FindAsync(input.Id) ?? throw Missing();
        if (input.Id > 0 && row.NextDue != input.OriginalDue) throw Missing();
        if (input.Id == 0 || row.NextDue != input.NextDue)
        {
            row.AnchorDay = input.NextDue.Day;
            row.NotifiedFor = null;
        }
        if (row.CategoryId != input.CategoryId) await CheckCategory(db,input.CategoryId);
        row.Title = input.Title.Trim();
        row.Kind = input.Kind;
        row.Amount = input.Amount;
        row.PaymentMethod = input.PaymentMethod;
        row.CategoryId = input.CategoryId;
        row.NextDue = input.NextDue;
        row.IntervalMonths = input.IntervalMonths;
        row.ReminderDays = input.ReminderDays;
        row.Active = input.Active;
        if (row.NotifyUserId == null || row.NotifyUserId == user)
            row.NotifyUserId = notify ? user : null;
        await db.SaveChangesAsync();
    }

    public async Task AdvanceAsync(int id, DateOnly expected, bool record)
    {
        await access.RequireAsync(Access.Transactions);
        await using var db = await factory.CreateDbContextAsync();
        var row = await db.RecurringEntries.FindAsync(id) ?? throw Missing();
        if (row.NextDue != expected || !row.Active) throw Missing();
        if (record)
        {
            await CheckCategory(db,row.CategoryId);
            db.Transactions.Add(new Transaction {
                Title = row.Title, CategoryId = row.CategoryId, Date = row.NextDue,
                Amount = row.Amount, PaymentMethod = row.PaymentMethod, Kind = row.Kind,
                Status = row.Kind == TransactionKind.Income ? TransactionStatus.Recorded : TransactionStatus.Draft
            });
        }
        row.Advance();
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { throw Missing(); }
    }

    public async Task DeleteAsync<T>(int id) where T : class
    {
        await access.RequireAsync(Access.Transactions);
        if (typeof(T) != typeof(MonthlyBudget) && typeof(T) != typeof(SavingsGoal) && typeof(T) != typeof(RecurringEntry))
            throw new ArgumentException("Unknown plan.");
        await using var db = await factory.CreateDbContextAsync();
        db.Remove(await db.Set<T>().FindAsync(id) ?? throw Missing());
        await db.SaveChangesAsync();
    }

    private static async Task CheckCategory(AppDbContext db, int id)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == id && c.IsActive))
            throw new ArgumentException("Select an active category.");
    }

    private static void CheckMoney(decimal amount)
    {
        if (amount <= 0 || decimal.Round(amount,2) != amount)
            throw new ArgumentException("Use a positive amount with up to two decimal places.");
    }

    private static ArgumentException Missing() => new("This item changed. Refresh the page and try again.");
}
