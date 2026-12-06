using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Queries.CheckInOps;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public abstract class AttendanceReportFilters
{
    public Guid YearId { get; init; }
    public DateOnly FromDate { get; init; }
    public DateOnly UntilDate { get; init; }
    public Guid? ClassId { get; init; }
    public string? PersonType { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;

    protected ReportFilters ToFilters() =>
        new(YearId, FromDate, UntilDate, ClassId, OptionalName<AttendancePersonType>(PersonType, "Loại hồ sơ"), Page, PageSize);

    protected static T? OptionalName<T>(string? value, string name) where T : struct, Enum
    {
        if (value is null)
            return null;
        if (Enum.TryParse<T>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) &&
            parsed.ToString().Equals(value, StringComparison.OrdinalIgnoreCase))
            return parsed;
        throw AndroidFailure.Validation($"{name} không hợp lệ.");
    }
}

public sealed class AttendanceReportRequest : AttendanceReportFilters, IActorApiRequest<AttendanceReport>
{
    public IRequest<AttendanceReport> ToRequest(Guid actorId) => new AttendanceReportQuery(actorId, ToFilters());
}

public sealed class AttendanceHistoryRequest : AttendanceReportFilters, IActorApiRequest<AttendanceHistory>
{
    [ReportFlatParameter("personId")]
    public Guid PersonId { get; init; }

    public IRequest<AttendanceHistory> ToRequest(Guid actorId) => new AttendanceHistoryQuery(actorId, PersonId, ToFilters());
}

public sealed class TimingReportRequest : AttendanceReportFilters, IActorApiRequest<TimingReport>
{
    [ReportFlatParameter("violation")]
    public string? Violation { get; init; }

    public IRequest<TimingReport> ToRequest(Guid actorId) =>
        new TimingReportQuery(actorId, ToFilters(), OptionalName<TimingViolation>(Violation, "Loại vi phạm"));
}

internal sealed class ReportFlatParameterAttribute : ModelBinderAttribute
{
    public ReportFlatParameterAttribute(string name) : base(typeof(ReportFlatParameterBinder))
    {
        Name = name;
        BindingSource = BindingSource.Query;
    }
}

internal sealed class ReportFlatParameterBinder(ILoggerFactory loggerFactory) : IModelBinder
{
    public async Task BindModelAsync(ModelBindingContext context)
    {
        // Filters accept the legacy "input." prefix. These former standalone parameters always use flat keys.
        var originalProvider = context.ValueProvider;
        context.ValueProvider = new FlatReportValueProvider(originalProvider, context.FieldName);
        try
        {
            await new SimpleTypeModelBinder(context.ModelType, loggerFactory).BindModelAsync(context);
        }
        finally
        {
            context.ValueProvider = originalProvider;
        }
    }

    private sealed class FlatReportValueProvider(IValueProvider source, string fieldName) : IValueProvider
    {
        public bool ContainsPrefix(string prefix) => source.ContainsPrefix(fieldName);

        public ValueProviderResult GetValue(string key) => source.GetValue(fieldName);
    }
}
