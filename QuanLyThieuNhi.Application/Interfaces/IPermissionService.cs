using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Interfaces
{
    public interface IPermissionService
    {
        Task<bool> HasPermissionAsync(Guid userId, string functionId, string actionId, CancellationToken ct);

        Task<IReadOnlyCollection<string>> GetPermissionAsync(Guid userId, CancellationToken ct);
    }
}
