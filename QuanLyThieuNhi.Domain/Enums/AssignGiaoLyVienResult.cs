using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Domain.Enums
{
    public enum AssignGiaoLyVienResult
    {
        Assigned,
        AccountNotFound,
        GiaoLyVienNotFound,
        AccountAlreadyLinked,
        GiaoLyVienAlreadyLinked,
        ConcurrentUpdate
    }
}
