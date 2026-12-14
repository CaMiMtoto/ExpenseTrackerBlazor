# Expense Tracker accounts

## Transactions and planning

All members share one ledger. The Manage transactions permission covers transaction changes, uploads, budgets, savings and schedules. Viewers can read these records and download attachments.

- Use Transactions for income and expenses. Existing /expenses links still work. Income is recorded immediately. Draft, submitted and approved expenses count toward spending. Rejected expenses are excluded.
- Configure Transactions:PaymentMethods and Attachments:ReceiptLimitMB in appsettings. One PDF, JPEG or PNG is stored per entry. Uploading a replacement overwrites it. The default limit is 5 MB.
- Monthly and category budgets are independent. Set an alert threshold per budget. These limits warn without blocking entries.
- Savings contributions change goal progress only. Edit the saved balance to correct it or reflect a withdrawal.
- Record creates one transaction on the due date. Skip advances the schedule without posting. A schedule starting January 31 returns to March 31 after February.
- Dashboard reminders appear during the selected lead time and remain visible until the occurrence is recorded, skipped or paused. One member can opt in to email per schedule. The running server checks every five minutes by default (Reminders:PollSeconds). Development uses the configured Mailpit server. Dates follow the application server’s local calendar.

## First administrator

The app uses only `ConnectionStrings:DefaultConnection` for expenses and Identity. Back up this database as a unit. Existing users keep their accounts after import.

## Code-first migrations

The only context is `AppDbContext`. For an empty database, configure DefaultConnection and run `dotnet ef database update` before starting the app. The current local database was verified and baselined already. Do not run the initial create script on populated databases without migration history. Compare their schemas against InitialSchema first.

After changing a model, run these commands from the project directory, replacing ChangeName with a description.

```powershell
dotnet ef migrations add ChangeName --output-dir Data/Migrations
dotnet ef migrations script --idempotent -o obj/deploy.sql
# Review the migration and back up your database before applying changes.
dotnet ef database update
dotnet ef migrations has-pending-model-changes
```

Commit migrations and the snapshot together. For production, apply reviewed SQL during deployment. Automatic startup migrations are off by default. Set `Database__ApplyMigrations=true` to opt in for local development.

Use `Transactions:PaymentMethods` for new dropdown choices. Historical values remain selectable on the records that use them. `Categories:InitialCategories` is applied only when both categories and roles are empty. Manage existing categories through the app. Configure password rules and lockout in `Identity`, recovery lifetime in `Identity:Tokens:TokenLifespan`, and request limits in `SignInLimit`. Environment variables override JSON with double underscores between sections.

## Local account configuration

For local development, open **Manage User Secrets** for ExpenseTrackerServerApp in Rider. Merge these keys into your existing user secrets, replacing the examples with your own values. Use a unique password with at least 12 characters, uppercase, lowercase, a number and a symbol.

```json
{
  "Bootstrap:Email": "admin@example.com",
  "Bootstrap:Password": "<your unique administrator password>",
  "Mail:BaseUrl": "https://localhost:7208",
  "Mail:Host": "smtp.example.com",
  "Mail:Port": 587,
  "Mail:Username": "your SMTP username",
  "Mail:Password": "your SMTP password",
  "Mail:From": "accounts@example.com"
}
```

Run the HTTPS launch profile in Development. The first two settings create an administrator on startup only if there are no users. Sign in at [the local login page](https://localhost:7208/login), then remove both Bootstrap entries. Mail settings can be added later. Restart after changing configuration.

For production use the hosting platform’s secret store. Environment variables use double underscores instead of colons. Set Mail__BaseUrl to the public HTTPS origin. Configure a verified sender and an SMTP service supporting STARTTLS. Persist ASP.NET Core data protection keys across deployments so links remain usable.

## Team access

Everyone can view the same expense records, including notes. Viewer is read-only. Administrator has full access. Use **Roles & permissions** to create custom roles, then **Users** to invite people and assign a role. Disable former members to revoke access. Changes to roles and access require signing in again.

## Verify recovery

1. Invite a test member and check the mailbox for a setup link. If delivery fails, correct the mail settings and request another link from **Forgot password?**.
2. Set a password, sign in, then sign out. Request a new reset link. The confirmation is identical for registered and unknown emails.
3. Set a new password within the configured link lifetime. Verify sign-in with the new password and that the used link is no longer accepted.
4. Check that Viewer can only read, reviewers can approve or reject submissions, and only administrators can open Users and Roles.



