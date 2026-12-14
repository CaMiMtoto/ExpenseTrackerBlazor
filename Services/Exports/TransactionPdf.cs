using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ExpenseTrackerServerApp.Services.Exports;

internal static class TransactionPdf
{
    private const string Ink = "#1C1C1A";
    private const string Muted = "#5A5852";
    private const string Accent = "#AA3526";
    private const string Plate = "#F2F1EE";
    private const string Rule = "#C8C7BF";

    public static byte[] Create(ExportRow row, LedgerFormat money)
    {
        var item = row.Item;
        var reference = $"TX-{item.Id:D6}";
        var generated = DateTime.UtcNow;
        using var logoStream = typeof(TransactionPdf).Assembly.GetManifestResourceStream("ExpenseTracker.Wallet.png")!;
        using var logoBytes = new MemoryStream();
        logoStream.CopyTo(logoBytes);
        var logo = logoBytes.ToArray();

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.MarginHorizontal(44);
                page.MarginVertical(38);
                page.DefaultTextStyle(style => style.FontFamily("Archivo").FontColor(Ink));

                page.Header().Column(column =>
                {
                    column.Item().Row(rowHeader =>
                    {
                        rowHeader.ConstantItem(27).Height(27).Image(logo);
                        rowHeader.ConstantItem(9);
                        rowHeader.RelativeItem().AlignBottom().Text("Expense Tracker").FontSize(18);
                        rowHeader.RelativeItem().AlignRight().Column(meta =>
                        {
                            meta.Item().AlignRight().Text("TRANSACTION RECORD").FontFamily("Geist Mono").FontSize(8).FontColor(Muted);
                            meta.Item().AlignRight().Text(reference).FontFamily("Geist Mono").FontSize(9);
                        });
                    });
                    column.Item().PaddingTop(14).LineHorizontal(1).LineColor(Ink);
                });

                page.Content().PaddingTop(24).Column(column =>
                {
                    column.Spacing(12);
                    column.Item().Row(rowTitle =>
                    {
                        rowTitle.RelativeItem().Text(item.Kind.ToString().ToUpperInvariant()).FontFamily("Geist Mono").FontSize(9).FontColor(Accent);
                        rowTitle.RelativeItem().AlignRight().Text(item.Date.ToString("yyyy-MM-dd")).FontFamily("Geist Mono").FontSize(9);
                    });
                    column.Item().Text(item.Title).FontSize(25);
                    column.Item().Background(Plate).Padding(16).Row(amountRow =>
                    {
                        amountRow.RelativeItem(3).Column(amountColumn =>
                        {
                            amountColumn.Item().Text("AMOUNT").FontFamily("Geist Mono").FontSize(8).FontColor(Muted);
                            amountColumn.Item().PaddingTop(9).Text(money.Amount(item.Amount)).FontSize(32);
                        });
                        amountRow.ConstantItem(1).Background(Rule);
                        amountRow.RelativeItem().PaddingLeft(18).Column(status =>
                        {
                            status.Item().Text("STATUS").FontFamily("Geist Mono").FontSize(8).FontColor(Muted);
                            status.Item().PaddingTop(12).Text(item.Status.ToString()).FontSize(18);
                        });
                    });

                    Field(column, "CATEGORY", row.Category);
                    Field(column, "PAYMENT METHOD", item.PaymentMethod);
                    Field(column, "RECEIPT OR INVOICE", row.Attachment ?? "No attachment");
                    Field(column, "NOTES", item.Notes);
                    if (!string.IsNullOrWhiteSpace(item.ReviewNote)) Field(column, "REVIEW NOTE", item.ReviewNote);

                    column.Item().PaddingTop(8).LineHorizontal(1).LineColor(Ink);
                    column.Item().PaddingTop(8).Row(created =>
                    {
                        created.RelativeItem().Column(detail =>
                        {
                            detail.Item().Text("CREATED  /  UTC").FontFamily("Geist Mono").FontSize(8).FontColor(Muted);
                            detail.Item().PaddingTop(4).Text(item.CreatedAt.ToString("yyyy-MM-dd HH:mm")).FontFamily("Geist Mono").FontSize(9);
                        });
                        if (item.ReviewedAt is DateTime reviewed)
                            created.RelativeItem().AlignRight().Column(detail =>
                            {
                                detail.Item().AlignRight().Text("REVIEWED  /  UTC").FontFamily("Geist Mono").FontSize(8).FontColor(Muted);
                                detail.Item().PaddingTop(4).AlignRight().Text(reviewed.ToString("yyyy-MM-dd HH:mm")).FontFamily("Geist Mono").FontSize(9);
                            });
                    });
                });

                page.Footer().PaddingTop(10).Row(footer =>
                {
                    footer.RelativeItem().Text($"GENERATED  {generated:yyyy-MM-dd HH:mm} UTC").FontFamily("Geist Mono").FontSize(8).FontColor(Muted);
                    footer.RelativeItem().AlignRight().Text(text =>
                    {
                        text.Span(reference + "    /    PAGE ").FontFamily("Geist Mono").FontSize(8).FontColor(Muted);
                        text.CurrentPageNumber().Format(pageNumber => (pageNumber ?? 0).ToString("D2")).FontFamily("Geist Mono").FontSize(8).FontColor(Muted);
                    });
                });
            });
        }).GeneratePdf();
    }

    private static void Field(ColumnDescriptor column, string name, string? value)
    {
        column.Item().ShowEntire().Column(field =>
        {
            field.Item().LineHorizontal(.7f).LineColor(Rule);
            field.Item().PaddingTop(8).Text(name).FontFamily("Geist Mono").FontSize(8).FontColor(Muted);
            field.Item().PaddingTop(5).Text(string.IsNullOrWhiteSpace(value) ? "Not provided" : value).FontSize(11);
        });
    }
}
