using Microsoft.AspNetCore.Authorization;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Infrastructure.Excel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuanLyThieuNhi.Infrastructure.Authorization;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Persistence;

namespace QuanLyThieuNhi.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddPersistence(configuration);
            services.AddSingleton<IExcelWorkbook, ClosedXmlWorkbook>();
            services.AddSingleton<IExcelTemplateDefinitions>(_ => XmlExcelTemplateDefinitions.LoadPackaged());
            services.AddAuthorization();
            services.Replace(ServiceDescriptor.Singleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>());
            services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
            return services;
        }
    }
}
