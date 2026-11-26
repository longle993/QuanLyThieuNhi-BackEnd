using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Domain.Constants.Authorization
{
    public class ActionInFunction
    {
        public string FunctionId { get; set; } = null!;
        public string ActionId { get; set; } = null!;
        public Function Function { get; set; } = default!;
        public SystemAction Action { get; set; } = default!;
    }
}
