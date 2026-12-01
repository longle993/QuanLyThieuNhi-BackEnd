using MediatR;

namespace QuanLyThieuNhi.Models.Interfaces
{
    public interface IApiRequest
    {
        IRequest ToRequest();
    }

    public interface IApiRequest<TData>
    {
        IRequest<TData> ToRequest();
    }
}
