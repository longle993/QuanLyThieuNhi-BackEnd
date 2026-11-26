using QuanLyThieuNhi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Domain.Entities
{
    public class BaseUserEntity : BaseEntity
    {
        public string TenThanh { get; set; } = string.Empty;
        public string HoTenDem { get; set; } = string.Empty;
        public string Ten { get; set; } = string.Empty;
        public DateOnly NgaySinh { get; set; }
        public Gender GioiTinh { get; set; }

    }
}
