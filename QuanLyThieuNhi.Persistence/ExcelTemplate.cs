using QuanLyThieuNhi.Application.Commands.Excel;

namespace QuanLyThieuNhi.Persistence;

public sealed class ExcelTemplate
{
    public ExcelDirection Direction { get; set; }
    public ExcelResource Resource { get; set; }
    public string TemplateId { get; set; } = string.Empty;
    public int Version { get; set; }
    public string Hash { get; set; } = string.Empty;
}
