using QuanLyThieuNhi.Application;
using QuanLyThieuNhi.Infrastructure;

namespace QuanLyThieuNhi.Installers
{
    public class ServiceInstaller : IInstaller
    {
        public void InstallServices(IServiceCollection services, IConfiguration configuration)
        {
            services.AddApplication();
            services.AddInfrastructure(configuration);
            
        }
    }
}
