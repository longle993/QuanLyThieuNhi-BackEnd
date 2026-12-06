using FluentValidation;
using QuanLyThieuNhi.Application.Commands.Android;
using Microsoft.AspNetCore.Diagnostics;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Middleware;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is AndroidFailure failure)
        {
            context.Response.StatusCode = failure.Status;
            await context.Response.WriteAsJsonAsync(new { title = failure.Message, message = failure.Message, code = failure.Code }, ct);
            return true;
        }

        if (exception is ValidationException validation &&
            (context.Request.Path.StartsWithSegments("/api/checkin-ops/reports") ||
             context.Request.Path.StartsWithSegments("/api/BaoCaoDiemDanh")))
        {
            var message = validation.Errors.FirstOrDefault()?.ErrorMessage ?? "Dữ liệu báo cáo không hợp lệ.";
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { title = message, message, code = "VALIDATION_ERROR" }, ct);
            return true;
        }

        var (statusCode, errors) = MapException(exception);

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "Lỗi khi xử lý request {TraceId}",
                context.TraceIdentifier);
        }

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(ApiResult<object>.Failure(errors), ct);

        return true;
    }

    private static (int StatusCode, IReadOnlyList<ApiResultError> Errors) MapException(Exception exception) => exception switch
        {
            ValidationException validation => (
                StatusCodes.Status400BadRequest,
                validation.Errors.Select(error => new ApiResultError(
                    ApiResultErrorCodes.ModelValidation,
                    error.ErrorMessage))
                    .DefaultIfEmpty(new ApiResultError(ApiResultErrorCodes.ModelValidation, validation.Message))
                    .ToArray()),

            AccountCreationException account => (
                account.Errors.Any(error =>
                    error.Code == nameof(ApiResultErrorCodes.Conflict))
                    ? StatusCodes.Status409Conflict
                    : StatusCodes.Status400BadRequest,
                account.Errors),

            NotFoundException => (
                StatusCodes.Status404NotFound,
                [new(ApiResultErrorCodes.NotFound, "Không tìm thấy tài nguyên.")]),

            AlreadyExistsException duplicate => (
                StatusCodes.Status409Conflict,
                [new(ApiResultErrorCodes.Conflict, duplicate.Message)]),

            ResourceConflictException conflict => (
                StatusCodes.Status409Conflict,
                [new(ApiResultErrorCodes.Conflict, conflict.Message)]),

            _ => (
                StatusCodes.Status500InternalServerError,
                [new(ApiResultErrorCodes.InternalServerError,
                    "Đã xảy ra lỗi khi xử lý yêu cầu.")])
        };
}
