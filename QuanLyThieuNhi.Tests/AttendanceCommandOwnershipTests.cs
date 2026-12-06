using QuanLyThieuNhi.Application.Commands.GhiDanhCommand;
using QuanLyThieuNhi.Models.Requests;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class AttendanceCommandOwnershipTests
{
    [Fact]
    public void CatechistAssignmentRequestsBelongToCatechistCommands()
    {
        var actor = Guid.NewGuid();
        var year = Guid.NewGuid();
        var classroom = Guid.NewGuid();
        var body = new CreateGiaoLyVienAssignmentRequest
        {
            Body = new(year, classroom, Guid.NewGuid(), new(2030, 1, 1), null)
        };
        var requests = new object[]
        {
            new LoadOpsAssignmentsRequest { YearId = year, ClassId = classroom }.ToRequest(actor),
            body.ToRequest(actor),
            new UpdateGiaoLyVienAssignmentRequest { Id = Guid.NewGuid(), Body = body.Body }.ToRequest(actor)
        };

        Assert.All(requests, request => Assert.Equal(
            "QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand", request.GetType().Namespace));
    }

    [Fact]
    public void StudentTransferRequestBelongsToEnrollmentCommands()
    {
        var request = new TransferOpsStudentRequest
        {
            Body = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new(2030, 1, 1))
        };

        Assert.Equal("QuanLyThieuNhi.Application.Commands.GhiDanhCommand",
            request.ToRequest(Guid.NewGuid()).GetType().Namespace);
    }

    [Fact]
    public void CheckInOpsDoesNotOwnCatalogRequestsOrHandlers()
    {
        var catalogTypes = typeof(TransferOpsStudent).Assembly.GetTypes().Where(type =>
            type.Namespace == "QuanLyThieuNhi.Application.Commands.CheckInOps");
        var retiredTypes = new[] { "IOpsPeople", "OpsPeopleHandler", "CatalogBulkDeleteHandler", "PreviewCatalogDelete", "DeleteCatalogItems" };

        Assert.DoesNotContain(catalogTypes, type => retiredTypes.Contains(type.Name));
    }
}
