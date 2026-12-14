using ClosedXML.Excel;

namespace ExpenseTrackerServerApp.Services.Exports;

internal static class TransactionWorkbook
{
    private const int Header = 6;
    private const string AmountFormat = "#,##0.00;[Red](#,##0.00);0.00";

    public static byte[] Create(List<ExportRow> rows, string symbol, DateTime generated)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Transactions");
        sheet.ShowGridLines = false;
        var ink = XLColor.FromHtml("#1C1C1A");
        var paper = XLColor.FromHtml("#F2F1EE");
        var accent = XLColor.FromHtml("#AA3526");
        sheet.Style.Font.FontName = "Calibri";
        sheet.Style.Font.FontSize = 11;
        sheet.Style.Font.FontColor = ink;
        sheet.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        var headings = new[] { "Reference","Date","Transaction","Type","Category","Method","Status",
            "Amount","Notes","Attachment","Created (UTC)","Reviewed (UTC)","Review note" };
        int[] widths = [16,16,34,15,26,20,17,22,48,32,23,23,48];
        for (var i = 0; i < headings.Length; i++)
        {
            sheet.Column(i+1).Width = widths[i];
            sheet.Cell(Header,i+1).Value = headings[i];
        }

        sheet.Range("A1:H1").Merge().FirstCell().Value = "  Expense Tracker    /    Transaction ledger";
        sheet.Range("I1:M1").Merge().FirstCell().Value = $"Generated {generated:yyyy-MM-dd HH:mm} UTC";
        sheet.Range("A1:M1").Style.Fill.BackgroundColor = paper;
        sheet.Range("A1:M1").Style.Border.BottomBorder = XLBorderStyleValues.Medium;
        sheet.Range("A1:M1").Style.Border.BottomBorderColor = accent;
        sheet.Range("A1:M1").Style.Font.FontColor = ink;
        sheet.Cell("A1").Style.Font.FontSize = 17;
        sheet.Row(1).Height = 38;
        sheet.Range("A2:H2").Merge().FirstCell().Value =
            "  Totals cover the full export. Spending excludes rejected expenses." +
            (string.IsNullOrWhiteSpace(symbol) ? "" : $"   Currency: {symbol}");
        sheet.Row(2).Height = 24;
        sheet.Row(3).Height = 19;
        sheet.Row(4).Height = 28;
        sheet.Row(5).Height = 8;

        var last = Header + rows.Count;
        var amounts = $"H7:H{last}";
        var types = $"D7:D{last}";
        void Summary(int col, string title, string formula, string format)
        {
            sheet.Range(3,col,3,col+1).Merge().FirstCell().Value = "  " + title;
            var value = sheet.Range(4,col,4,col+1).Merge().FirstCell();
            if (rows.Count == 0) value.Value = 0;
            else value.FormulaA1 = formula;
            value.Style.NumberFormat.Format = format;
            value.Style.Font.FontSize = 15;
            value.Style.Font.Bold = true;
            value.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            value.Style.Alignment.Indent = 1;
            sheet.Range(3,col,4,col+1).Style.Fill.BackgroundColor = paper;
            sheet.Range(3,col,3,col+1).Style.Font.FontColor = accent;
        }
        Summary(1,"ENTRIES",$"COUNTA(A7:A{last})","#,##0");
        Summary(3,"INCOME",$"SUMIF({types},\"Income\",{amounts})",AmountFormat);
        Summary(5,"SPENDING",$"SUMIFS({amounts},{types},\"Expense\",G7:G{last},\"<>Rejected\")",AmountFormat);
        Summary(7,"NET CASH FLOW","C4-E4",AmountFormat);

        var header = sheet.Range(Header,1,Header,headings.Length);
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#E3E2DF");
        header.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        header.Style.Font.FontColor = ink;
        header.Style.Font.Bold = true;
        sheet.Row(Header).Height = 26;
        sheet.SheetView.Freeze(Header,2);
        sheet.Range(Header,1,last,headings.Length).SetAutoFilter();

        for (var index = 0; index < rows.Count; index++)
        {
            var (item,category,file) = rows[index];
            var row = sheet.Row(Header+1+index);
            var lines = 1;
            void Text(int column, string? text)
            {
                if (string.IsNullOrEmpty(text)) return;
                // Assign literal values, including titles that start with an equals sign.
                row.Cell(column).Value = text;
                row.Cell(column).Style.Alignment.WrapText = true;
                var capacity = widths[column-1]-4;
                lines = Math.Max(lines,text.ReplaceLineEndings("\n").Split('\n')
                    .Sum(line => Math.Max(1,(line.Length + capacity - 1)/capacity)));
            }
            row.Cell(1).Value = $"TX-{item.Id:D6}";
            row.Cell(2).Value = item.Date.ToDateTime(TimeOnly.MinValue);
            Text(3,item.Title);
            Text(4,item.Kind.ToString());
            Text(5,category);
            Text(6,item.PaymentMethod);
            Text(7,item.Status.ToString());
            row.Cell(8).Value = item.Amount;
            Text(9,item.Notes);
            Text(10,file);
            row.Cell(11).Value = item.CreatedAt;
            if (item.ReviewedAt.HasValue) row.Cell(12).Value = item.ReviewedAt.Value;
            Text(13,item.ReviewNote);
            row.Height = Math.Min(405, lines*16+9);
            if (index % 2 == 1)
                sheet.Range(index+7,1,index+7,headings.Length).Style.Fill.BackgroundColor = paper;
        }
        if (rows.Count > 0)
        {
            sheet.Range($"B7:B{last}").Style.NumberFormat.Format = "yyyy-mm-dd";
            sheet.Range($"H7:H{last}").Style.NumberFormat.Format = AmountFormat;
            sheet.Range($"K7:L{last}").Style.NumberFormat.Format = "yyyy-mm-dd hh:mm";
        }
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.SetRowsToRepeatAtTop(1,Header);
        sheet.PageSetup.FitToPages(1,0);
        using var output = new MemoryStream();
        book.SaveAs(output,new SaveOptions { EvaluateFormulasBeforeSaving = true });
        return output.ToArray();
    }
}


