using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Domain.Constants.Authorization
{
    public class Permission
    {
        public Guid RoleId { get; set; }
        public string FunctionId { get; set; } = null!;
        public string ActionId { get; set; } = null!;
        public Role Role { get; set; } = default!;
        public ActionInFunction ActionInFunction { get; set; } = default!;
    }
}
