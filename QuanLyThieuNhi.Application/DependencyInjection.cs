using FluentValidation;
using QuanLyThieuNhi.Application.Commands.Excel;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Application.Common.Behaviors;
using System.Reflection;

namespace QuanLyThieuNhi.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<ExcelTemplateSelection>();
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
