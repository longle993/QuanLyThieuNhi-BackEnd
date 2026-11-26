using System;

namespace QuanLyThieuNhi.Application.Exceptions
{
    public sealed class AlreadyExistsException(string message) : Exception(message)
    {
    }
}
