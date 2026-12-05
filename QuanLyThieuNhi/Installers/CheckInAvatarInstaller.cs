using QuanLyThieuNhi.Services;

namespace QuanLyThieuNhi.Installers;

public sealed class CheckInAvatarInstaller : IInstaller
{
    public void InstallServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddSingleton<CheckInAvatarStore>();
}
