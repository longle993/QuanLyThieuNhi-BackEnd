using QuanLyThieuNhi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Domain.Entities.UserEntities
{
    public class Lop : BaseEntity
    {
        public PhanNganh PhanNganh { get; set; }
        public string TenLop { get; set; } = string.Empty;
        public int SoLuong { get; set; }
        public Guid NamHocId { get; set; }
        public NamHoc NamHoc { get; set; } = null!;
    }
}
