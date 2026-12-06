using MediatR;

namespace QuanLyThieuNhi.Models.Interfaces;

public interface IRawApiRequest<TResponse>
{
    IRequest<TResponse> ToRequest();
}
