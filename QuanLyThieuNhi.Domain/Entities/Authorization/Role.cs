
using Microsoft.AspNetCore.Identity;

namespace QuanLyThieuNhi.Domain.Constants.Authorization
{
    public class Role : IdentityRole<Guid>
    {
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public ICollection<Permission> Permissions { get; set; } = new List<Permission>();
    }
}
