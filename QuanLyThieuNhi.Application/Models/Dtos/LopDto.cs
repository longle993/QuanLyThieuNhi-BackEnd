using QuanLyThieuNhi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

using QuanLyThieuNhi.Application.Extensions;

namespace QuanLyThieuNhi.Application.Models.Dtos
{
    public record LopDto(Guid Id, string TenLop, PhanNganh PhanNganh, Guid NamHocId)
    {
        public string TenPhanNganh => PhanNganh.ToDisplayName();
    }
}
