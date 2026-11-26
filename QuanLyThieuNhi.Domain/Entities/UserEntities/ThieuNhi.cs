using QuanLyThieuNhi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Domain.Entities.UserEntities
{
    public class ThieuNhi : BaseUserEntity
    {
        public Lop Lop { get; set; } = new Lop();
        public string SoDienThoaiPhuHuynh { get; set; } = string.Empty;
    }
}
