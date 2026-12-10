using Microsoft.EntityFrameworkCore;
using SharedBills.Api.Data;
using SharedBills.Api.Services;
using SharedBills.Api.Services.Agent;
using SharedBills.Api.Services.Auth;

var builder = WebApplication.CreateBuilder(args);

// הגדרות מקומיות (סיסמת SMTP, פרטי תשלום) - הקובץ לא נכנס ל-git
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddControllers();

// CORS - מאפשר ל-React לפנות ל-API
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// מייל: תור שליחה + שירות רקע
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.Configure<ReportOptions>(builder.Configuration.GetSection("Report"));
builder.Services.AddScoped<EmailOutboxService>();
builder.Services.AddScoped<EmailOutboxProcessor>();
builder.Services.AddHostedService<EmailOutboxWorker>();

// כניסה בסיסמה: אסימונים בזיכרון, ואיפוס במייל כשיש חיבור
builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection("Auth"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(sp =>
{
    var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AuthOptions>>().Value;
    return new AuthState(
        sp.GetRequiredService<TimeProvider>(),
        TimeSpan.FromHours(Math.Max(1, options.SessionHours)));
});
builder.Services.AddSingleton<IPasswordResetMailer, PasswordResetMailer>();
builder.Services.AddScoped<AuthService>();

// חישובים (משותף לקונטרולר ולסוכן)
builder.Services.AddScoped<CalculationService>();

// עוזר AI: הליבה עובדת גם בלי אינטרנט, והעוזר מתבטל בנעימות כשאין חיבור
builder.Services.Configure<AgentOptions>(builder.Configuration.GetSection("Agent"));
builder.Services.PostConfigure<AgentOptions>(options =>
{
    if (string.IsNullOrWhiteSpace(options.ApiKey))
        options.ApiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") ?? string.Empty;
});
builder.Services.AddSingleton<AgentConversationStore>();
builder.Services.AddHttpClient<IClaudeMessagesClient, ClaudeMessagesClient>(client =>
{
    client.BaseAddress = new Uri("https://api.anthropic.com/");
    client.Timeout = TimeSpan.FromSeconds(120);
});
builder.Services.AddScoped<IAgentToolbox, AgentToolbox>();
builder.Services.AddScoped<AgentService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Frontend");
app.UseMiddleware<AuthMiddleware>();

app.MapControllers();

app.Run();
