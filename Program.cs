using ExpenseTrackerServerApp.Services.Exports;
using Microsoft.AspNetCore.Identity;

using System.Threading.RateLimiting;
using ExpenseTrackerServerApp.Components;
using ExpenseTrackerServerApp.Data;
using ExpenseTrackerServerApp.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddSingleton<LedgerFormat>();
builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<PlanningService>();
builder.Services.AddHostedService<ReminderWorker>();



builder.Services.AddIdentity<Member,IdentityRole>(o => {
    o.User.RequireUniqueEmail = true;
    builder.Configuration.GetRequiredSection("Identity:Password").Bind(o.Password);
    builder.Configuration.GetRequiredSection("Identity:Lockout").Bind(o.Lockout);
}).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();
builder.Services.Configure<DataProtectionTokenProviderOptions>(builder.Configuration.GetRequiredSection("Identity:Tokens"));
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
builder.Services.ConfigureApplicationCookie(o => {
    o.LoginPath = "/login";
    o.AccessDeniedPath = "/denied";
    o.Cookie.HttpOnly = true;
});
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<Access>();
builder.Services.AddScoped<Recovery>();
builder.Services.AddScoped<AccountMail>();
builder.Services.AddOptions<EmailChangeOptions>()
    .BindConfiguration("EmailChange")
    .Validate(o => o is { LifetimeMinutes: > 0, MaximumAttempts: > 0, ResendSeconds: > 0 })
    .ValidateOnStart();
builder.Services.AddRazorPages(o => {
    foreach (var route in new[] {"forgot","reset","denied"})
        o.Conventions.AddPageRoute("/Account",route);
});
builder.Services.AddRateLimiter(o => {
    o.RejectionStatusCode = 429;
    o.AddPolicy("account", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue<int>("SignInLimit:Requests"), Window = builder.Configuration.GetValue<TimeSpan>("SignInLimit:Window") }));
});
var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
        await db.Database.MigrateAsync();
    await db.InitializeAsync(scope.ServiceProvider, app.Configuration);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapRazorPages();
app.MapTransactionExports();

app.MapGet("/receipts/{id:int}", async (int id, AppDbContext db, HttpContext http) =>
{
    http.Response.Headers.CacheControl = "no-store";
    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
    var receipt = await db.Receipts.AsNoTracking().SingleOrDefaultAsync(r => r.TransactionId == id);
    return receipt == null ? Results.NotFound() : Results.File(receipt.Content,receipt.ContentType,receipt.FileName);
}).RequireAuthorization();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();








