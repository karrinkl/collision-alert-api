using CollisionAlert.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CollisionAlert.Application;

public static class DependencyInjection
{
    /// <summary>Регистрирует сервисы приложения в контейнере зависимостей.</summary>
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<CameraService>();
        services.AddScoped<AlarmService>();
        services.AddScoped<IncidentService>();
        services.AddScoped<DictionaryService>();
        return services;
    }
}
