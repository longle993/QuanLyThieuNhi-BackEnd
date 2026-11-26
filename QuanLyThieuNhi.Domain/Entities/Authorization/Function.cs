using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Domain.Constants.Authorization
{
    public class Function
    {
        public string Id { get; set; } = null!;
        public string Name { get; set; } = null!;
        public string? Url { get; set; }
        public string? ParentId { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        public Function? Parent { get; set; }
        public ICollection<Function> Children { get; set; } = new List<Function>();
        public ICollection<ActionInFunction> ActionInFunctions { get; set; } = new List<ActionInFunction>();
    }
}
