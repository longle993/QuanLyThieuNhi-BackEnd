using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Domain.Constants.Authorization
{
    public class SystemAction
    {
        public string Id { get; set; } = null!;
        public string Name { get; set; } = null!;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        public ICollection<ActionInFunction> ActionInFunctions { get; set; } = new List<ActionInFunction>();

    }
}
