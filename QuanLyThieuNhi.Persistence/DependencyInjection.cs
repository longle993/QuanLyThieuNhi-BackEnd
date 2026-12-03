using Microsoft.Extensions.Configuration;
using QuanLyThieuNhi.Application.Commands.Excel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Persistence.Configurations;
using QuanLyThieuNhi.Persistence.Repositories;
using QuanLyThieuNhi.Persistence.Identity;
using QuanLyThieuNhi.Persistence.Services;
using QuanLyThieuNhi.Domain.Entities.Authorization;

namespace QuanLyThieuNhi.Persistence
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
        {
            var dbConfig = new DatabaseConfiguration();
            configuration.GetSection("SQLConfiguration").Bind(dbConfig);

            services.AddDbContext<AppDbContext>(options => options.UseSqlServer(dbConfig.ConnectionString));
            services.AddScoped<IExcelStore, ExcelStore>();
            services.AddScoped<IExcelTemplateCatalog, ExcelTemplateCatalog>();
            services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());
            services.AddIdentity<ApplicationUser, Role>()
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders();

            services.AddScoped<IdentitySeeder>();
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<IPermissionService, PermissionService>();
            services.AddScoped<ILopService, LopService>();
            services.AddScoped<IGiaoLyVienService, GiaoLyVienService>();
            services.AddScoped<IThieuNhiService, ThieuNhiService>();
            services.AddScoped<INamHocService, NamHocService>();
            services.AddScoped<IGhiDanhService, GhiDanhService>();
            services.AddScoped<ILichDiemDanhService, LichDiemDanhService>();
            services.AddScoped<IPersonQrCodeService, PersonQrCodeService>();


            return services;
        }
    }
}
