using Application.Interface;
using DataLayer.Application.Interface;
using DataLayer.Domain.Entities;
using DataLayer.Infrastructure.Config;
using DataLayer.Infrastructure.Interface;
using DataLayer.Infrastructure.Persistence;
using DataLayer.Infrastructure.Repositories;
using Infrastructure.Clients;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure DbContext with SQL Server
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                configuration["ApplicationSettings:DbConnectionString"]));
        // reads from the correct section
        
        services.AddTransient<DataLayer.Application.Interface.IApplicationDbContext,ApplicationDbContext>();
        services.AddTransient<ApplicationDbContext>();
        services.AddTransient<IDetailRepository<Detail>, DetailRepository>();
        services.AddTransient<ILocationRepository<Location>, LocationRepository>();
        services.AddSingleton<IMqttManagedClient, AMSMqttManagedClient>();
        services.AddSingleton<IConfig, Config>();
        // services.AddTransient<AMSMqttManagedClient>();
        return services;
    }
}
