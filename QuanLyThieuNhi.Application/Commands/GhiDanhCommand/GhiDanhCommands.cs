using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Commands.GhiDanhCommand;

public sealed record CreateGhiDanhCommand(Guid ThieuNhiId, Guid LopId, Guid NamHocId) : IRequest<Guid>;
public sealed record UpdateGhiDanhCommand(Guid Id, Guid LopId) : IRequest;
public sealed record DeleteGhiDanhCommand(Guid Id) : IRequest;

public sealed class CreateGhiDanhCommandValidator : AbstractValidator<CreateGhiDanhCommand>
{
    public CreateGhiDanhCommandValidator()
    {
        RuleFor(x => x.ThieuNhiId).NotEmpty();
        RuleFor(x => x.LopId).NotEmpty();
        RuleFor(x => x.NamHocId).NotEmpty();
    }
}

public sealed class UpdateGhiDanhCommandValidator : AbstractValidator<UpdateGhiDanhCommand>
{
    public UpdateGhiDanhCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.LopId).NotEmpty();
    }
}

public sealed class DeleteGhiDanhCommandValidator : AbstractValidator<DeleteGhiDanhCommand>
{
    public DeleteGhiDanhCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class CreateGhiDanhCommandHandler(
    IGhiDanhService service, IThieuNhiService thieuNhiService, ILopService lopService, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateGhiDanhCommand, Guid>
{
    public async Task<Guid> Handle(CreateGhiDanhCommand request, CancellationToken ct)
    {
        if (!await thieuNhiService.ExistsAsync(request.ThieuNhiId, ct))
        {
            throw new NotFoundException(nameof(ThieuNhi), request.ThieuNhiId);
        }

        var lop = await lopService.GetByIdAsync(request.LopId, ct)
            ?? throw new NotFoundException(nameof(Lop), request.LopId);
        if (lop.NamHocId != request.NamHocId)
        {
            throw new ResourceConflictException("Lớp không thuộc năm học đã chọn.");
        }
        if (await service.GetByChildAndYearAsync(request.ThieuNhiId, request.NamHocId, ct) is not null)
        {
            throw new AlreadyExistsException("Thiếu nhi đã ghi danh trong năm học này.");
        }

        var ghiDanh = GhiDanh.Create(request.ThieuNhiId, lop, DateTime.UtcNow);
        service.Add(ghiDanh);
        await unitOfWork.SaveChangesAsync(ct);
        return ghiDanh.Id;
    }
}

internal sealed class UpdateGhiDanhCommandHandler(IGhiDanhService service, ILopService lopService, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateGhiDanhCommand>
{
    public async Task Handle(UpdateGhiDanhCommand request, CancellationToken ct)
    {
        var ghiDanh = await service.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException(nameof(GhiDanh), request.Id);
        var lop = await lopService.GetByIdAsync(request.LopId, ct)
            ?? throw new NotFoundException(nameof(Lop), request.LopId);
        if (lop.NamHocId != ghiDanh.NamHocId)
        {
            throw new ResourceConflictException("Lớp không thuộc năm học của bản ghi ghi danh.");
        }

        ghiDanh.MoveTo(lop, DateTime.UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
    }
}

internal sealed class DeleteGhiDanhCommandHandler(IGhiDanhService service, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteGhiDanhCommand>
{
    public async Task Handle(DeleteGhiDanhCommand request, CancellationToken ct)
    {
        var ghiDanh = await service.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException(nameof(GhiDanh), request.Id);
        service.Remove(ghiDanh);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
