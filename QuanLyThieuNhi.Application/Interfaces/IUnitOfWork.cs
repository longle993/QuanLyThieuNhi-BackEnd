using QuanLyThieuNhi.Domain.Entities.UserEntities;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Interfaces
{
    public interface IUnitOfWork
    {
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
