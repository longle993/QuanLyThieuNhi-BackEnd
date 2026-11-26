using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Domain.Entities.UserEntities
{
    public class GiaoLyVien : BaseUserEntity
    {

        public string Email { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
    }
}
