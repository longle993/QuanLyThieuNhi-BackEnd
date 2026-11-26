using Microsoft.AspNetCore.Identity;


namespace QuanLyThieuNhi.Persistence.Identity
{
    public sealed class ApplicationUser : IdentityUser<Guid>
    {
        public Guid? GiaoLyVienId { get; set; }
    }
}
