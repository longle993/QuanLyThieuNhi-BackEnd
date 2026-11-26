using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Queries.Account
{
    public record GetAccountByIdQuery(Guid Id) : IRequest<AccountDto?>;
    public class GetAccountByIdQueryHandler : IRequestHandler<GetAccountByIdQuery, AccountDto?>
    {
        private readonly IAccountService _accountService;
        public GetAccountByIdQueryHandler(IAccountService accountService)
        {
            _accountService = accountService;
        }
        public Task<AccountDto?> Handle(GetAccountByIdQuery request, CancellationToken cancellationToken)
        {
            return _accountService.GetByIdAsync(request.Id, cancellationToken);
        }
    }
}
