# <img src="wwwroot/expense-logo.png" width="34" alt=""> Expense Tracker

A shared money journal for households and small teams. Record income and expenses, keep receipts with each transaction, and see how much remains in your monthly budget.

**.NET 10** · **Blazor Interactive Server** · **EF Core** · **SQL Server** · **ASP.NET Core Identity** · **Bootstrap 5.3 & Sass**

[Quick start](#quick-start) · [How the ledger works](#how-the-ledger-works) · [Development](#development) · [Account setup](ACCOUNT-SETUP.md)

## Features

| Area | What you can do |
| --- | --- |
| Dashboard | Compare income and spending, review six months of trends, and spot budget warnings and upcoming payments. |
| Transactions | Search, filter, edit, and delete entries. Record Cash, MoMo, Bank, or Card payments and attach a PDF, JPEG, or PNG. |
| Budgets | Set a monthly limit for the whole ledger or one category. Choose when each warning appears. |
| Savings | Set a target and optional deadline, add contributions, and track progress toward a car, land, or an emergency fund. |
| Recurring entries | Schedule rent, school fees, subscriptions, and salary. Receive dashboard reminders and opt in to email notifications. |
| Accounts | Invite members, assign roles, review expenses, manage your profile, and recover a forgotten password. |

> **Shared ledger** — Every active member can read the same financial records, notes, and attachments. Roles control who can make changes, review expenses, or administer accounts.

## Quick start

These instructions use PowerShell and SQL Server LocalDB on Windows. To use another SQL Server instance, change the connection string.

### 1. Restore the project

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [SQL Server LocalDB](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb). Run the commands from the directory containing `ExpenseTrackerServerApp.csproj`.

```powershell
dotnet restore
dotnet dev-certs https --trust
dotnet ef --version
```

If the EF CLI is missing, run `dotnet tool install --global dotnet-ef --version "10.*"`.

### 2. Configure the first administrator

Open **Manage User Secrets** in Rider or Visual Studio. Merge these settings into your local secrets file. Replace the sample email and password before starting the app.

```json
{
  "ConnectionStrings:DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=ExpenseTrackerDb;Trusted_Connection=True;TrustServerCertificate=True",
  "Bootstrap:Email": "admin@example.test",
  "Bootstrap:Password": "<choose a unique password>",
  "Mail:BaseUrl": "https://localhost:7208",
  "Mail:From": "accounts@example.test"
}
```

The app creates the first administrator only when the users table is empty. Changing the bootstrap settings does not reset an existing account.

### 3. Start local email

To test invitations, password resets, email verification, and reminders, install [Mailpit](https://mailpit.axllent.org/docs/install/) and run `mailpit` in a separate terminal.

The Development profile sends mail to `127.0.0.1:1025`. Open the [Mailpit inbox](http://localhost:8025) to view captured messages. You can skip this step if you only need the ledger.

### 4. Apply migrations and run

> If your database already has application tables but no `__EFMigrationsHistory`, read the [migration notes](ACCOUNT-SETUP.md#code-first-migrations) before applying the initial migration.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update
dotnet run --launch-profile https
```

Open [Expense Tracker](https://localhost:7208/login) and sign in. After the first successful sign-in, remove both `Bootstrap` entries from User Secrets and any copies in development settings. Keep real credentials out of source control.

## Export transactions

- **PDF** — Open a transaction and choose **View PDF** to preview and print the formatted A4 record, or **Download PDF** to save it. The PDF includes the attachment name. Download the original file separately from the transaction.
- **Excel** — On **Transactions**, set the filters, select **Apply**, then **Export Excel**. The workbook includes every matching page. Select **Reset** first to export the full ledger. Excel filters change the visible rows while the summary covers the full export.

Exports include notes and review details. Keep downloaded files private.

## How the ledger works

- **Cash flow** is monthly income minus non-rejected expenses. Income is recorded immediately. Expenses start as drafts and can be submitted for approval or rejection.
- **Budgets** include draft, submitted, and approved expenses. Overall and category limits are independent. Warnings do not block further spending.
- **Savings contributions** update goal progress without creating an expense. Edit the saved amount to correct a balance or reflect a withdrawal.
- **Recurring entries** stay pending until you choose **Record** or **Skip**. Record adds one transaction dated on the scheduled day. Both actions advance the next due date. Neither initiates a bank payment.
- **Reminders** follow the server’s local calendar. The server must be running to send email reminders.

### Try it with an empty ledger

1. In **Budgets**, set this month’s overall limit to 1,000 and the alert threshold to 80%.
2. In **Transactions**, log income of 2,000 and an expense of 850 dated this month.
3. Open **Dashboard**. You should see **1,150.00** in net cash flow and a budget warning at **85%** of the limit.
4. Create a recurring entry due today, select **Email me a reminder**, and check Mailpit after the next reminder cycle.

## Development

### Project map

| Path | Purpose |
| --- | --- |
| [Components/Pages](Components/Pages) | Dashboard, ledger, financial planning, and administration |
| [Pages](Pages) | Sign-in, recovery, and account form handlers |
| [Models](Models) | Financial records and validation rules |
| [Services](Services) | Calculations, permissions, reminders, and email delivery |
| [Data](Data) | Shared `AppDbContext`, Identity mappings, and code-first migrations |
| [Styles](Styles) | Ledgerleaf theme, Bootstrap variables, typography, and layouts |

### Customize the interface

The responsive Ledgerleaf theme pairs Archivo headings with Geist Mono ledger rows and supports light and dark modes. The compiled stylesheet is included in `wwwroot/app.css`.

To change the theme, install [Node.js](https://nodejs.org/) with npm and edit the Sass sources. Start with [`Styles/_variables.scss`](Styles/_variables.scss) for colors, typography, and spacing.

```powershell
npm ci
npm run css          # Compile once
npm run css:watch    # Recompile while editing
```

When Sass is installed, the .NET build also recompiles changed theme sources.

### Change the database schema

One SQL Server database stores financial records, attachments, and accounts. After changing a model, generate and review the migration before applying it.

```powershell
dotnet ef migrations add DescribeYourChange --output-dir Data/Migrations
dotnet ef migrations has-pending-model-changes
dotnet ef database update
dotnet build --configuration Release
```

Commit migrations and the model snapshot together. Before deployment, back up the database and review the SQL generated by `dotnet ef migrations script --idempotent -o obj/deploy.sql`.

### Configuration reference

| Setting | Purpose | Default |
| --- | --- | --- |
| `Transactions:CurrencySymbol` | Prefix for displayed amounts | Empty |
| `Attachments:ReceiptLimitMB` | Size limit for one attachment per transaction | 5 MB |
| `Transactions:PaymentMethods` | Choices for new transactions | Cash, MoMo, Bank, Card |
| `Reminders:PollSeconds` | Time between reminder checks | 300 seconds |
| `Database:ApplyMigrations` | Apply pending migrations on startup | `false` |
| `Identity:Tokens:TokenLifespan` | Invitation and password reset link lifetime | 30 minutes |

Environment variables use double underscores between sections, for example `Mail__BaseUrl`. See [Account setup](ACCOUNT-SETUP.md) for production SMTP, role management, and recovery checks.

