using MediatR;

namespace QuanLyThieuNhi.Models.Interfaces;

public interface IActorApiRequest<TResponse>
{
    IRequest<TResponse> ToRequest(Guid actorId);
}
