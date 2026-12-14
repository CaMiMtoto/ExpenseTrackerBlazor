using ExpenseTrackerServerApp.Data;
using ExpenseTrackerServerApp.Models;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;

namespace ExpenseTrackerServerApp.Services.Exports;

internal static class TransactionExports
{
    public static void MapTransactionExports(this WebApplication app)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        FontManager.RegisterFontFromEmbeddedResource(typeof(TransactionExports).Assembly, "ExpenseTracker.Archivo.ttf");
        FontManager.RegisterFontFromEmbeddedResource(typeof(TransactionExports).Assembly, "ExpenseTracker.GeistMono.ttf");
        var group = app.MapGroup("/exports").RequireAuthorization();
        group.AddEndpointFilter(async (context, next) =>
        {
            var headers = context.HttpContext.Response.Headers;
            headers.CacheControl = "private, no-store";
            headers["X-Content-Type-Options"] = "nosniff";
            return await next(context);
        });
        group.MapGet("/transactions/{id:int}.pdf", Pdf);
        group.MapGet("/transactions.xlsx", Excel);
    }

    private static async Task<IResult> Pdf(int id, bool? download, AppDbContext db, LedgerFormat money,
        HttpResponse response, CancellationToken cancellation)
    {
        var record = await Project(db.Transactions.AsNoTracking().Where(e => e.Id == id))
            .SingleOrDefaultAsync(cancellation);
        if (record == null) return Results.NotFound();
        var name = $"transaction-{id:D6}.pdf";
        if (download != true) response.Headers.ContentDisposition = $"inline; filename={name}";
        return Results.File(TransactionPdf.Create(record, money), "application/pdf", download == true ? name : null);
    }

    private static async Task<IResult> Excel(TransactionStatus? status, int? categoryId, string? search,
        DateOnly? from, DateOnly? to, TransactionKind? kind, AppDbContext db, LedgerFormat money,
        CancellationToken cancellation)
    {
        if (from > to) return Results.BadRequest("Start date must precede or equal end date.");
        var query = TransactionService.Filtered(db,status,categoryId,search,from,to,kind);
        var rows = await Project(query).ToListAsync(cancellation);
        var now = DateTime.UtcNow;
        return Results.File(TransactionWorkbook.Create(rows,money.Symbol,now),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"transactions-{now:yyyy-MM-dd}.xlsx");
    }

    // Include the filename without loading any attachments into memory.
    private static IQueryable<ExportRow> Project(IQueryable<Transaction> query) =>
        query.Select(e => new ExportRow(e, e.Category!.Name,
            e.Attachment == null ? null : e.Attachment.FileName));
}

internal record ExportRow(Transaction Item, string Category, string? Attachment);
