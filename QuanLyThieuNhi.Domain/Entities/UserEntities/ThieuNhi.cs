using QuanLyThieuNhi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Domain.Entities.UserEntities
{
    public class ThieuNhi : BaseUserEntity
    {
        public ICollection<GhiDanh> GhiDanhs { get; } = new List<GhiDanh>();
        public string SoDienThoaiPhuHuynh { get; set; } = string.Empty;
    }
}
