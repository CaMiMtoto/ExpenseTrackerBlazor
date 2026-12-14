using ExpenseTrackerServerApp.Data;
using ExpenseTrackerServerApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTrackerServerApp.Services;

public class TransactionService(IDbContextFactory<AppDbContext> contextFactory, Access access)
{
    public async Task<List<Category>> GetCategoriesAsync()
    {
        await access.RequireAsync();
        await using var db = await contextFactory.CreateDbContextAsync();
        return await db.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<List<Transaction>> GetTransactionsAsync(TransactionStatus? status = null, int? categoryId = null, string? search = null, DateOnly? from = null, DateOnly? to = null, int? page = null, int size = 10, TransactionKind? kind = null)
    {
        await access.RequireAsync();
        await using var db = await contextFactory.CreateDbContextAsync();
        var ordered = Filtered(db, status, categoryId, search, from, to, kind);
        return await (page.HasValue ? ordered.Skip(page.Value * size).Take(size + 1) : ordered)
            .ToListAsync();
    }

    internal static IOrderedQueryable<Transaction> Filtered(AppDbContext db, TransactionStatus? status,
        int? categoryId, string? search, DateOnly? from, DateOnly? to, TransactionKind? kind)
    {
        var query = db.Transactions
            .Include(e => e.Category)
            .AsNoTracking()
            .AsQueryable();

        if (kind.HasValue) query = query.Where(e => e.Kind == kind);
        if (status.HasValue)
            query = query.Where(e => e.Status == status.Value);

        if (categoryId is > 0)
            query = query.Where(e => e.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(e =>
                e.Title.ToLower().Contains(term) ||
                (e.PaymentMethod != null && e.PaymentMethod.ToLower().Contains(term)) ||
                (e.Category != null && e.Category.Name.ToLower().Contains(term)) ||
                (e.Notes != null && e.Notes.ToLower().Contains(term)));
        }

        if (from.HasValue) query = query.Where(e => e.Date >= from.Value);
        if (to.HasValue) query = query.Where(e => e.Date <= to.Value);
        return query
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.Id);
    }

    public async Task<Transaction?> GetByIdAsync(int id)
    {
        await access.RequireAsync();
        await using var db = await contextFactory.CreateDbContextAsync();
        var item = await db.Transactions.Include(e => e.Category).AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (item != null)
            item.Attachment = await db.Receipts.Where(r => r.TransactionId == id)
                .Select(r => new Receipt { FileName = r.FileName }).FirstOrDefaultAsync();
        return item;
    }

    public async Task<Transaction> SaveAsync(Transaction item, Receipt? upload = null, bool remove = false)
    {
        await access.RequireAsync(Access.Transactions);
        await using var db = await contextFactory.CreateDbContextAsync();

        if (!Enum.IsDefined(item.Kind) || item.Amount != decimal.Round(item.Amount,2))
            throw new ArgumentException("Choose a transaction type and use up to two decimal places.");
        var row = item.Id == 0 ? null : await db.Transactions.FindAsync(item.Id);
        if (item.Id != 0 && row == null) throw new ArgumentException("Expense no longer exists.");
        if (row?.CategoryId != item.CategoryId &&
            !await db.Categories.AnyAsync(c => c.Id == item.CategoryId && c.IsActive))
            throw new ArgumentException("Select an active category.");
        if (row == null)
        {
            item.Status = item.Kind == TransactionKind.Income ? TransactionStatus.Recorded : TransactionStatus.Draft;
            item.Attachment = upload;
            item.Category = null;
            item.CreatedAt = DateTime.UtcNow;
            db.Transactions.Add(item);
        }
        else
        {
            if (row.Kind != item.Kind)
            {
                if (row.Status is not (TransactionStatus.Recorded or TransactionStatus.Draft))
                    throw new ArgumentException("Reviewed or submitted expenses cannot change type.");
                row.Kind = item.Kind;
                row.Status = row.Kind == TransactionKind.Income ? TransactionStatus.Recorded : TransactionStatus.Draft;
            }
            if (upload != null || remove)
            {
                var existing = await db.Receipts.FindAsync(item.Id);
                if (upload != null)
                {
                    var file = existing ?? db.Receipts.Add(new Receipt { TransactionId = item.Id }).Entity;
                    file.FileName = upload.FileName;
                    file.ContentType = upload.ContentType;
                    file.Content = upload.Content;
                }
                else if (existing != null) db.Receipts.Remove(existing);
            }
            row.Title = item.Title.Trim();
            row.Amount = item.Amount;
            row.Date = item.Date;
            row.CategoryId = item.CategoryId;
            row.PaymentMethod = item.PaymentMethod;
            row.Notes = item.Notes;
        }

        await db.SaveChangesAsync();
        return row ?? item;
    }

    public async Task UpdateStatusAsync(int id, TransactionStatus newStatus, string? reviewNote = null)
    {
        await access.RequireAsync(newStatus == TransactionStatus.Submitted ? Access.Transactions : Access.Review);
        await using var db = await contextFactory.CreateDbContextAsync();

        var expected = newStatus == TransactionStatus.Submitted ? TransactionStatus.Draft : TransactionStatus.Submitted;
        if (newStatus is not (TransactionStatus.Submitted or TransactionStatus.Approved or TransactionStatus.Rejected))
            throw new ArgumentException("Invalid status.");
        DateTime? reviewed = expected == TransactionStatus.Submitted ? DateTime.UtcNow : null;
        var changed = await db.Transactions.Where(e => e.Id == id && e.Kind == TransactionKind.Expense && e.Status == expected)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Status, newStatus)
                .SetProperty(e => e.ReviewedAt, reviewed).SetProperty(e => e.ReviewNote, reviewNote));
        if (changed == 0) throw new ArgumentException("Expense changed. Refresh and try again.");
    }

    public async Task<List<Transaction>> DashboardAsync()
    {
        await access.RequireAsync();
        await using var db = await contextFactory.CreateDbContextAsync();
        return await db.Transactions.Select(e => new Transaction {
            Kind = e.Kind, Date = e.Date, Amount = e.Amount, Status = e.Status,
            CategoryId = e.CategoryId
        }).ToListAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await access.RequireAsync(Access.Transactions);
        await using var db = await contextFactory.CreateDbContextAsync();
        await db.Transactions.Where(e => e.Id == id).ExecuteDeleteAsync();
    }
    
}




