using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Controllers;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CatalogRequestOwnershipTests
{
    [Theory]
    [InlineData(typeof(NamHocController), "NamHoc", nameof(NamHocController.AttendanceYears))]
    [InlineData(typeof(LopController), "Lop", nameof(LopController.AttendanceClasses))]
    [InlineData(typeof(ThieuNhiController), "ThieuNhi", nameof(ThieuNhiController.AttendanceStudents))]
    [InlineData(typeof(GiaoLyVienController), "GiaoLyVien", nameof(GiaoLyVienController.AttendanceCatechists))]
    public async Task CatalogActionsSendRequestsOwnedByTheirResource(Type controllerType, string resource, string attendanceAction)
    {
        var actor = Guid.NewGuid();
        var sender = new RecordingSender();
        using var services = new ServiceCollection().AddSingleton<ISender>(sender)
            .AddSingleton<IAuthorizationService, AllowAuthorization>().BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, actor.ToString())]));
        var controller = (BaseController)Activator.CreateInstance(controllerType)!;
        controller.ControllerContext = new ControllerContext { HttpContext = context };

        foreach (var action in new[] { "PreviewDelete", "DeleteBulk", "Delete" })
            Assert.Equal($"QuanLyThieuNhi.Application.Commands.{resource}Command", await SendThroughAction(action));

        Assert.Equal($"QuanLyThieuNhi.Application.Queries.{resource}", await SendThroughAction(attendanceAction));

        async Task<string?> SendThroughAction(string action)
        {
            var method = controllerType.GetMethod(action)!;
            var arguments = method.GetParameters().Select(parameter => parameter.ParameterType == typeof(CancellationToken)
                ? (object)CancellationToken.None : CreateRequest(parameter.ParameterType)).ToArray();
            await (Task)method.Invoke(controller, arguments)!;
            var request = Assert.Single(sender.Requests);
            sender.Requests.Clear();
            return request.GetType().Namespace;
        }
    }

    private static object CreateRequest(Type requestType)
    {
        var ids = new[] { Guid.NewGuid() };
        var request = requestType.GetConstructor([typeof(Guid[])])?.Invoke([ids]) ?? Activator.CreateInstance(requestType)!;
        requestType.GetProperty("Id")?.SetValue(request, ids[0]);
        var body = requestType.GetProperty("Body");
        if (body is not null && body.GetValue(request) is null)
            body.SetValue(request, Activator.CreateInstance(body.PropertyType, [ids]));
        return request;
    }

    private sealed class RecordingSender : ISender
    {
        public List<object> Requests { get; } = [];

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return Task.FromResult(default(TResponse)!);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest
        {
            Requests.Add(request);
            return Task.CompletedTask;
        }

        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class AllowAuthorization : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(AuthorizationResult.Success());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource,
            IEnumerable<IAuthorizationRequirement> requirements) => throw new NotSupportedException();
    }
}
