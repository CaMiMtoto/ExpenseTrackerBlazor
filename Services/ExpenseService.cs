using ExpenseTrackerServerApp.Data;
using ExpenseTrackerServerApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTrackerServerApp.Services;

public class ExpenseService(IDbContextFactory<AppDbContext> contextFactory, Access access)
{
    public async Task<List<ExpenseCategory>> GetCategoriesAsync()
    {
        await access.RequireAsync();
        await using var db = await contextFactory.CreateDbContextAsync();
        return await db.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<List<ExpenseItem>> GetExpensesAsync(ExpenseStatus? status = null, int? categoryId = null, string? search = null, DateOnly? from = null, DateOnly? to = null, int? page = null, int size = 10, TransactionKind? kind = null)
    {
        await access.RequireAsync();
        await using var db = await contextFactory.CreateDbContextAsync();
        var query = db.Expenses
            .Include(e => e.Category)
            .AsNoTracking()
            .AsQueryable();

        if (kind.HasValue) query = query.Where(e => e.Kind == kind);
        if (status.HasValue)
            query = query.Where(e => e.Status == status.Value);

        if (categoryId.HasValue && categoryId.Value > 0)
            query = query.Where(e => e.ExpenseCategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(e =>
                e.Title.ToLower().Contains(term) ||
                (e.PaymentMethod != null && e.PaymentMethod.ToLower().Contains(term)) ||
                (e.Category != null && e.Category.Name.ToLower().Contains(term)) ||
                (e.Notes != null && e.Notes.ToLower().Contains(term)));
        }

        if (from.HasValue) query = query.Where(e => e.ExpenseDate >= from.Value);
        if (to.HasValue) query = query.Where(e => e.ExpenseDate <= to.Value);
        var ordered = query
            .OrderByDescending(e => e.ExpenseDate)
            .ThenByDescending(e => e.Id);
        return await (page.HasValue ? ordered.Skip(page.Value * size).Take(size + 1) : ordered)
            .ToListAsync();
    }

    public async Task<ExpenseItem?> GetByIdAsync(int id)
    {
        await access.RequireAsync();
        await using var db = await contextFactory.CreateDbContextAsync();
        var item = await db.Expenses.Include(e => e.Category).AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (item != null)
            item.Attachment = await db.Receipts.Where(r => r.ExpenseItemId == id)
                .Select(r => new Receipt { FileName = r.FileName }).FirstOrDefaultAsync();
        return item;
    }

    public async Task<ExpenseItem> SaveAsync(ExpenseItem item, Receipt? upload = null, bool remove = false)
    {
        await access.RequireAsync(Access.Expenses);
        await using var db = await contextFactory.CreateDbContextAsync();

        if (!Enum.IsDefined(item.Kind) || item.Amount != decimal.Round(item.Amount,2))
            throw new ArgumentException("Choose a transaction type and use up to two decimal places.");
        var row = item.Id == 0 ? null : await db.Expenses.FindAsync(item.Id);
        if (item.Id != 0 && row == null) throw new ArgumentException("Expense no longer exists.");
        if (row?.ExpenseCategoryId != item.ExpenseCategoryId &&
            !await db.Categories.AnyAsync(c => c.Id == item.ExpenseCategoryId && c.IsActive))
            throw new ArgumentException("Select an active category.");
        if (row == null)
        {
            item.Status = item.Kind == TransactionKind.Income ? ExpenseStatus.Recorded : ExpenseStatus.Draft;
            item.Attachment = upload;
            item.Category = null;
            item.CreatedAt = DateTime.UtcNow;
            db.Expenses.Add(item);
        }
        else
        {
            if (row.Kind != item.Kind)
            {
                if (row.Status is not (ExpenseStatus.Recorded or ExpenseStatus.Draft))
                    throw new ArgumentException("Reviewed or submitted expenses cannot change type.");
                row.Kind = item.Kind;
                row.Status = row.Kind == TransactionKind.Income ? ExpenseStatus.Recorded : ExpenseStatus.Draft;
            }
            if (upload != null || remove)
            {
                var existing = await db.Receipts.FindAsync(item.Id);
                if (upload != null)
                {
                    var file = existing ?? db.Receipts.Add(new Receipt { ExpenseItemId = item.Id }).Entity;
                    file.FileName = upload.FileName;
                    file.ContentType = upload.ContentType;
                    file.Content = upload.Content;
                }
                else if (existing != null) db.Receipts.Remove(existing);
            }
            row.Title = item.Title.Trim();
            row.Amount = item.Amount;
            row.ExpenseDate = item.ExpenseDate;
            row.ExpenseCategoryId = item.ExpenseCategoryId;
            row.PaymentMethod = item.PaymentMethod;
            row.Notes = item.Notes;
        }

        await db.SaveChangesAsync();
        return row ?? item;
    }

    public async Task UpdateStatusAsync(int id, ExpenseStatus newStatus, string? reviewNote = null)
    {
        await access.RequireAsync(newStatus == ExpenseStatus.Submitted ? Access.Expenses : Access.Review);
        await using var db = await contextFactory.CreateDbContextAsync();

        var expected = newStatus == ExpenseStatus.Submitted ? ExpenseStatus.Draft : ExpenseStatus.Submitted;
        if (newStatus is not (ExpenseStatus.Submitted or ExpenseStatus.Approved or ExpenseStatus.Rejected))
            throw new ArgumentException("Invalid status.");
        DateTime? reviewed = expected == ExpenseStatus.Submitted ? DateTime.UtcNow : null;
        var changed = await db.Expenses.Where(e => e.Id == id && e.Kind == TransactionKind.Expense && e.Status == expected)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Status, newStatus)
                .SetProperty(e => e.ReviewedAt, reviewed).SetProperty(e => e.ReviewNote, reviewNote));
        if (changed == 0) throw new ArgumentException("Expense changed. Refresh and try again.");
    }

    public async Task<List<ExpenseItem>> DashboardAsync()
    {
        await access.RequireAsync();
        await using var db = await contextFactory.CreateDbContextAsync();
        return await db.Expenses.Select(e => new ExpenseItem {
            Kind = e.Kind, ExpenseDate = e.ExpenseDate, Amount = e.Amount, Status = e.Status,
            ExpenseCategoryId = e.ExpenseCategoryId
        }).ToListAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await access.RequireAsync(Access.Expenses);
        await using var db = await contextFactory.CreateDbContextAsync();
        await db.Expenses.Where(e => e.Id == id).ExecuteDeleteAsync();
    }
    
}



