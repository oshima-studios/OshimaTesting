using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging.Console;
using Milimoe.FunGame.WebAPI.Services;
using Oshima.Core;
using Oshima.FunGame.Interfaces;
using Oshima.FunGame.OshimaModules;
using Oshima.FunGame.Services.BotServices;
using Oshima.FunGame.Services.SystemServices;
using Oshima.FunGame.Utilities;
using Oshima.FunGame.WebAPI.Controllers;
using Oshima.FunGame.WebAPI.Services;
using Scalar.AspNetCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole(options =>
{
    options.FormatterName = ConsoleFormatterNames.Simple;
});
builder.Logging.AddSimpleConsole(options =>
{
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
    options.IncludeScopes = true;
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAnyOrigin", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = "ApiTokensBearer";
    options.DefaultChallengeScheme = "ApiTokensBearer";
}).AddScheme<AuthenticationSchemeOptions, ApiTokensBearerHandler>("ApiTokensBearer", null)
.AddScheme<AuthenticationSchemeOptions, CustomBearerAuthenticationHandler>("CustomBearer", options => { });
builder.Services.AddControllersWithViews();
builder.Services.AddOpenApi();
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<BotConfig>();
builder.Services.AddSingleton<SQLConnectionConfig>();
builder.Services.AddSingleton<CharacterModule>();
builder.Services.AddSingleton<ItemModule>();
builder.Services.AddSingleton<SkillModule>();
builder.Services.AddHostedService<SystemInitializeService>();
builder.Services.AddScoped<MySQLHelper>();
builder.Services.AddScoped<SQLiteHelper>();
builder.Services.AddScoped(SQLConnectionConfig.NewSQLHelper);
builder.Services.AddScoped<SQLTableInitializeService>();
builder.Services.AddHostedService<QQBotWebSocketService>();
builder.Services.AddScoped<QQBotService>();
builder.Services.AddScoped<RainBOTService>();
builder.Services.AddScoped<FunGameController>();
builder.Services.AddScoped<QQController>();
builder.Services.AddScoped<TestController>();
builder.Services.AddScoped<CSBettingService>();
builder.Services.AddScoped<CSBettingController>();
builder.Services.AddHostedService<SystemInitializedService>();
builder.Services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
builder.Services.AddHostedService<QueuedHostedService>();

OSMCore.InitOSMCore();

WebApplication app = builder.Build();

app.UseCors("AllowAnyOrigin");
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
