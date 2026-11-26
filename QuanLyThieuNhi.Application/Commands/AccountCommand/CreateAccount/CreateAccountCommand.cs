using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Commands.AccountCommand.CreateAccount
{
    public record CreateAccountCommand(
        string UserName,
        string Password,
        string ConfirmPassword,
        string? Email,
        string? PhoneNumber) : IRequest<Guid>;
}
