using CollisionAlert.Api.Hubs;
using CollisionAlert.Api.Middleware;
using CollisionAlert.Application;
using CollisionAlert.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<AlarmHub>("/hubs/alarms");

app.Run();

/// <summary>Точка входа при развёртывании. Корень композиции тестами
/// не проверяется.</summary>
public partial class Program;
