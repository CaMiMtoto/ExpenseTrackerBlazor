using System.Globalization;

namespace ExpenseTrackerServerApp.Services;

public sealed class LedgerFormat(IConfiguration configuration)
{
    public string Symbol => configuration["Transactions:CurrencySymbol"] ?? "";
    public string Amount(decimal value) => Symbol + value.ToString("N2", CultureInfo.CurrentCulture);
}
