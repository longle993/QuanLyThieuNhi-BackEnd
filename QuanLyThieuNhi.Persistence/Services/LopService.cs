using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace QuanLyThieuNhi.Persistence.Services
{
    public class LopService(AppDbContext context) : ILopService
    {
        public void Add(Lop lop)
        {
            context.Lops.Add(lop);
        }

        public Task<bool> AnyAsync(Expression<Func<Lop, bool>> predicate, CancellationToken ct)
        {
            return context.Lops.AnyAsync(predicate, ct);
        }

        public async Task<Lop?> GetByIdAsync(Guid id, CancellationToken ct)
        {
            return await context.Lops.FindAsync(new object[] { id }, ct);
        }
    }
}
