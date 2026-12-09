using System.Reflection;
using CardAccessManagement.Application.Auth.Common;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Application.Devices.Adms;
using Microsoft.Extensions.Hosting;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        var assembly = Assembly.GetExecutingAssembly();

        builder.Services.AddValidatorsFromAssembly(assembly);
        builder.Services.AddScoped<IAuthSessionService, AuthSessionService>();
        builder.Services.AddScoped<IAdmsDeviceService, AdmsDeviceService>();
        RegisterHandlers(builder.Services, assembly);
    }

    private static void RegisterHandlers(IServiceCollection services, Assembly assembly)
    {
        Type[] handlerInterfaces =
        [
            typeof(ICommandHandler<,>),
            typeof(ICommandHandler<>),
            typeof(IQueryHandler<,>),
        ];

        var registrations = assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false })
            .SelectMany(t => t.GetInterfaces()
                .Where(i => i.IsGenericType && handlerInterfaces.Contains(i.GetGenericTypeDefinition()))
                .Select(i => (Service: i, Implementation: t)));

        foreach (var (service, implementation) in registrations)
        {
            services.AddScoped(service, implementation);
        }
    }
}
