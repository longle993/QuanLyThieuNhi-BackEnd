using FluentValidation;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.UpdateGiaoLyVien;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.UpdateGiaoLyVien
{
   public class UpdateGiaoLyVienCommandValidator : AbstractValidator<UpdateGiaoLyVienCommand>
    {
        public UpdateGiaoLyVienCommandValidator()
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.TenThanh).NotEmpty().WithMessage("Tên thánh không được để trống").MaximumLength(50);
            RuleFor(x => x.HoTenDem).NotEmpty().WithMessage("Họ tên đệm không được để trống").MaximumLength(50);
            RuleFor(x => x.Ten).NotEmpty().WithMessage("Tên không được để trống").MaximumLength(50);
            RuleFor(x => x.NgaySinh).NotEmpty().WithMessage("Ngày sinh không được để trống");
            RuleFor(x => x.GioiTinh).IsInEnum().WithMessage("Giới tính không hợp lệ");
        }
    }
}
