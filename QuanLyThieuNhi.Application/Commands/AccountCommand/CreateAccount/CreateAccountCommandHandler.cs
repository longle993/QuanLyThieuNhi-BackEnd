using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Commands.AccountCommand.CreateAccount
{
    public class CreateAccountCommandHandler(IAccountService service) : IRequestHandler<CreateAccountCommand, Guid>
    {
        public Task<Guid> Handle(CreateAccountCommand request, CancellationToken cancellationToken)
        {
            return service.CreateAsync(
                request.UserName,
                request.Password,
                request.ConfirmPassword,
                request.Email,
                request.PhoneNumber,
                cancellationToken
            );
        }
    }
}
