using QuanLyThieuNhi.Application.Commands.Excel;

namespace QuanLyThieuNhi.Persistence;

public sealed class ExcelImportReceipt
{
    public Guid UserId { get; set; }
    public ExcelResource Resource { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Fingerprint { get; set; } = string.Empty;
    public string Report { get; set; } = string.Empty;
}
