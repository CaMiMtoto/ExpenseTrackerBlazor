using ExpenseTrackerServerApp.Data;
using ExpenseTrackerServerApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTrackerServerApp.Services;

public record CategoryRow(Category Category, int Count, decimal Total);

public class CategoryService(IDbContextFactory<AppDbContext> factory, Access access)
{
    public async Task<List<CategoryRow>> ListAsync(int? id = null)
    {
        await access.RequireAsync();
        await using var db = await factory.CreateDbContextAsync();
        return await db.Categories.AsNoTracking().Where(c => id == null || c.Id == id)
            .OrderBy(c => c.Name).Select(c => new CategoryRow(c,
                db.Transactions.Count(e => e.CategoryId == c.Id && e.Kind == TransactionKind.Expense && e.Status != TransactionStatus.Rejected),
                db.Transactions.Where(e => e.CategoryId == c.Id && e.Kind == TransactionKind.Expense && e.Status != TransactionStatus.Rejected).Sum(e => e.Amount))).ToListAsync();
    }

    public async Task SaveAsync(Category input, bool toggle = false)
    {
        await access.RequireAsync(Access.Categories);
        await using var db = await factory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var row = input.Id == 0 ? db.Categories.Add(new Category()).Entity :
            await db.Categories.FindAsync(input.Id) ?? throw new ArgumentException("Category no longer exists.");
        if (toggle) row.IsActive = !row.IsActive;
        else
        {
            var name = input.Name.Trim();
            if (name.Length is 0 or > 80) throw new ArgumentException("Enter a valid category name.");
            if (await db.Categories.AnyAsync(c => c.Id != input.Id && c.Name.Trim().ToUpper() == name.ToUpper()))
                throw new ArgumentException("This category name is already in use.");
            row.Name = name;
            row.IsActive = input.IsActive;
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await access.RequireAsync(Access.Categories);
        await using var db = await factory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (await db.Transactions.AnyAsync(e => e.CategoryId == id))
            throw new ArgumentException("This category has transactions. Deactivate it instead.");
        if (await db.Budgets.AnyAsync(b => b.CategoryId == id) || await db.RecurringEntries.AnyAsync(r => r.CategoryId == id))
            throw new ArgumentException("This category is used in a budget or schedule. Deactivate it instead.");
        await db.Categories.Where(c => c.Id == id).ExecuteDeleteAsync();
        await transaction.CommitAsync();
    }
}



