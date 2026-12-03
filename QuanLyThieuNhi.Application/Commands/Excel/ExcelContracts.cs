using QuanLyThieuNhi.Domain.Entities;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Application.Commands.Excel;

public enum ExcelResource { Lop, GiaoLyVien, ThieuNhi }
public enum ExcelMode { Skip, Replace }
public enum ExcelDirection { Import, Export }
public enum ExcelFieldType { String, Guid, Date, Gender, PhanNganh, Number, Phone, Email }

public sealed record ExcelTemplateKey(ExcelDirection Direction, ExcelResource Resource, string TemplateId);
public sealed record ExcelTemplateRevision(ExcelTemplateKey Key, int Version, string Hash);
public sealed record ExcelLayout(string FontName, double FontSize, int TitleRow, int SubtitleRow, int HeaderRow, int DataRow);
public sealed record ExcelTemplateField(string ColumnName, string Header, ExcelFieldType Type, int SourceOrdinal,
    string FieldName, Func<IReadOnlyDictionary<string, object?>, bool>? Check = null);
public sealed record ExcelTemplateDefinition(ExcelTemplateRevision Revision, ExcelLayout Layout, string Title, string Subtitle,
    IReadOnlyList<ExcelResource> Sources, IReadOnlyList<ExcelTemplateField> Fields);

public sealed record ExcelRow(int Number, BaseEntity Entity, string? Error = null, Guid? Id = null, Lop? Class = null,
    IReadOnlySet<string>? PresentFields = null);
public sealed record ExcelRowResult(int Row, string Action, string Reason, Guid? ExistingId = null, Guid? Id = null,
    IReadOnlyList<Guid>? CandidateIds = null);
public sealed record ExcelReport(int Total, int Created, int Replaced, int Skipped, int Errors,
    bool Committed, IReadOnlyList<ExcelRowResult> Rows);
public sealed record ExcelDownload(byte[] Content, string Name);
public sealed record ExcelExportFilter(Guid? NamHocId, PhanNganh? PhanNganh = null, Guid? LopId = null,
    UserStatus? Status = null);
