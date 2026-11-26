using System;
using System.Collections.Generic;
using System.Text;
using QuanLyThieuNhi.Domain.Enums;


namespace QuanLyThieuNhi.Domain.Entities
{
    public class BaseEntity
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public UserStatus Status { get; set; } = UserStatus.Active;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
