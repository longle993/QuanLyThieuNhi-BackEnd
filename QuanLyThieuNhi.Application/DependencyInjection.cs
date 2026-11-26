using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Application.Common.Behaviors;
using System.Reflection;

namespace QuanLyThieuNhi.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
                cfg.AddOpenBehavior(typeof(ValidationBehaviors<,>));
            });

            return services;
        }
    }
}
