using Microsoft.EntityFrameworkCore;
using SharedBills.Api.Data;
using SharedBills.Api.Services;
using SharedBills.Api.Services.Agent;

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

app.MapControllers();

app.Run();
