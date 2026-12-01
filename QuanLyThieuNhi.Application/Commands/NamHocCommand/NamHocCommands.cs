using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Commands.NamHocCommand;

public sealed record CreateNamHocCommand(string TenNamHoc, DateOnly TuNgay, DateOnly DenNgay) : IRequest<Guid>;
public sealed record UpdateNamHocCommand(Guid Id, string TenNamHoc, DateOnly TuNgay, DateOnly DenNgay) : IRequest;
public sealed record DeleteNamHocCommand(Guid Id) : IRequest;

public sealed class CreateNamHocCommandValidator : AbstractValidator<CreateNamHocCommand>
{
    public CreateNamHocCommandValidator()
    {
        RuleFor(x => x.TenNamHoc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.TuNgay).NotEmpty();
        RuleFor(x => x.DenNgay).NotEmpty().GreaterThanOrEqualTo(x => x.TuNgay);
    }
}

public sealed class UpdateNamHocCommandValidator : AbstractValidator<UpdateNamHocCommand>
{
    public UpdateNamHocCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.TenNamHoc).NotEmpty().MaximumLength(50);
        RuleFor(x => x.TuNgay).NotEmpty();
        RuleFor(x => x.DenNgay).NotEmpty().GreaterThanOrEqualTo(x => x.TuNgay);
    }
}

public sealed class DeleteNamHocCommandValidator : AbstractValidator<DeleteNamHocCommand>
{
    public DeleteNamHocCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class CreateNamHocCommandHandler(INamHocService service, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateNamHocCommand, Guid>
{
    public async Task<Guid> Handle(CreateNamHocCommand request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var namHoc = new NamHoc
        {
            TenNamHoc = request.TenNamHoc,
            TuNgay = request.TuNgay,
            DenNgay = request.DenNgay,
            CreatedAt = now,
            UpdatedAt = now
        };
        service.Add(namHoc);
        await unitOfWork.SaveChangesAsync(ct);
        return namHoc.Id;
    }
}

internal sealed class UpdateNamHocCommandHandler(INamHocService service, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateNamHocCommand>
{
    public async Task Handle(UpdateNamHocCommand request, CancellationToken ct)
    {
        var namHoc = await service.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException(nameof(NamHoc), request.Id);
        namHoc.TenNamHoc = request.TenNamHoc;
        namHoc.TuNgay = request.TuNgay;
        namHoc.DenNgay = request.DenNgay;
        namHoc.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);
    }
}

internal sealed class DeleteNamHocCommandHandler(INamHocService service, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteNamHocCommand>
{
    public async Task Handle(DeleteNamHocCommand request, CancellationToken ct)
    {
        var namHoc = await service.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException(nameof(NamHoc), request.Id);
        if (await service.HasLopAsync(request.Id, ct))
        {
            throw new ResourceConflictException("Năm học vẫn còn lớp.");
        }

        service.Remove(namHoc);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
