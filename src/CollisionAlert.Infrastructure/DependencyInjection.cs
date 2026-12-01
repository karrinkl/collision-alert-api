using System.Text;
using CollisionAlert.Application.Abstractions;
using CollisionAlert.Infrastructure.Notifications;
using CollisionAlert.Infrastructure.Persistence;
using CollisionAlert.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace CollisionAlert.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Регистрирует службы инфраструктуры: PostgreSQL, Argon2id,
    /// JWT и канал оповещения служб. Тестовый проект к инфраструктуре
    /// не подключается.</summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Default")));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAlarmRepository, AlarmRepository>();
        services.AddScoped<ICameraRepository, CameraRepository>();
        services.AddScoped<IIncidentRepository, IncidentRepository>();
        services.AddScoped<IOperatorRepository, OperatorRepository>();
        services.AddScoped<IDictionaryRepository, DictionaryRepository>();
        services.AddSingleton<IPasswordHasher, Argon2IdPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddScoped<IServiceNotificationSender,
            LoggingServiceNotificationSender>();
        var key = configuration["Jwt:Key"];
        if (!string.IsNullOrEmpty(key))
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                    options.TokenValidationParameters =
                        new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidIssuer = configuration["Jwt:Issuer"]
                                ?? "collision-alert",
                            ValidateAudience = true,
                            ValidAudience = configuration["Jwt:Audience"]
                                ?? "collision-alert",
                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey = new SymmetricSecurityKey(
                                Encoding.UTF8.GetBytes(key)),
                            ValidateLifetime = true
                        });
            services.AddAuthorization();
        }
        return services;
    }
}
