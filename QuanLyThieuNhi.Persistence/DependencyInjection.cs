using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Commands.GhiDanhCommand;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Application.Queries.CheckInOps;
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

            services.TryAddSingleton(TimeProvider.System);
            services.AddScoped<AndroidAuthService>();
            services.AddScoped<IAndroidAuth>(provider => provider.GetRequiredService<AndroidAuthService>());
            services.AddScoped<IAndroidYears, AndroidYearsService>();
            services.AddScoped<AttendanceScope>();
            services.AddScoped<AndroidAttendanceQueries>();
            services.AddScoped<IAndroidAttendanceQueries>(provider => provider.GetRequiredService<AndroidAttendanceQueries>());
            services.AddScoped<AndroidAttendanceManagement>();
            services.AddScoped<IManageAndroidAttendance>(provider => provider.GetRequiredService<AndroidAttendanceManagement>());
            services.AddScoped<CheckInOpsScope>();
            services.AddScoped<IOpsCalendar, CheckInOpsCalendar>();
            services.AddScoped<ICatalogDeleteDependencies, CatalogDeleteDependencies>();
            services.AddScoped<IAttendanceCatalogReader, AttendanceCatalogReader>();
            services.AddScoped<ICatechistAssignments, CatechistAssignments>();
            services.AddScoped<IStudentClassTransfer, StudentClassTransfer>();
            services.AddScoped<IOpsCorrections, CheckInOpsCorrections>();
            services.AddScoped<IAttendanceReports, AttendanceReports>();
            services.AddScoped<IDashboardLayoutStore, DashboardLayoutStore>();
            services.AddScoped<ICheckInAccountAdministrationQueries, CheckInAccountAdministrationQueries>();
            services.AddScoped<IAndroidCheckIn, AndroidCheckInService>();
            services.AddScoped<LegacyCredentialImporter>();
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
