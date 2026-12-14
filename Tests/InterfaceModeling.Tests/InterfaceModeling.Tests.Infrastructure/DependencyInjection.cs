using Intent.RoslynWeaver.Attributes;
using InterfaceModeling.Tests.Domain.Common.Interfaces;
using InterfaceModeling.Tests.Domain.Repositories.Customers;
using InterfaceModeling.Tests.Infrastructure.Configuration;
using InterfaceModeling.Tests.Infrastructure.Persistence;
using InterfaceModeling.Tests.Infrastructure.Repositories.Customers;
using InterfaceModeling.Tests.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Infrastructure.DependencyInjection.DependencyInjection", Version = "1.0")]

namespace InterfaceModeling.Tests.Infrastructure
{
    public static class DependencyInjection
    {
        [IntentMerge]
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<ApplicationDbContext>((sp, options) =>
            {
                options.UseInMemoryDatabase("DefaultConnection");
                options.UseLazyLoadingProxies();
            });
            services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ApplicationDbContext>());
            services.AddScoped<IScopedExecutor, ScopedExecutor>();
            services.AddScoped<IScopedMediator, ScopedMediator>();
            services.AddTransient<ICustomerRepository, CustomerRepository>();
            services.AddTransient<IOrderRepository, OrderRepository>();
            services.AddMassTransitConfiguration(configuration);
            return services;
        }
    }
}