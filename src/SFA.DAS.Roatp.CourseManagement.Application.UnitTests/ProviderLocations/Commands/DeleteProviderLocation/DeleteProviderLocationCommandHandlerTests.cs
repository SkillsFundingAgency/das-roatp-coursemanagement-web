using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.CourseManagement.Application.ProviderLocations.Commands.DeleteProviderLocation;
using SFA.DAS.Roatp.CourseManagement.Domain;
using SFA.DAS.Roatp.CourseManagement.Domain.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.Roatp.CourseManagement.Application.UnitTests.ProviderLocations.Commands.DeleteProviderLocation;

[TestFixture]
public class DeleteProviderLocationCommandHandlerTests
{
    [Test, MoqAutoData]
    public async Task WhenDeletingProviderLocation_ThenSendsUserDetailsAsHeaders(
        [Frozen] Mock<IApiClient> apiClientMock,
        DeleteProviderLocationCommand request,
        DeleteProviderLocationCommandHandler sut)
    {
        var expectedUrl = $"providers/{request.Ukprn}/locations/{request.Id}";
        apiClientMock.Setup(a => a.Delete(
                expectedUrl,
                It.Is<IReadOnlyDictionary<string, string>>(headers =>
                    headers[Constants.RequestHeaders.UserId] == request.UserId
                    && headers[Constants.RequestHeaders.UserDisplayName] == request.UserDisplayName)))
            .ReturnsAsync(HttpStatusCode.NoContent);

        await sut.Handle(request, new CancellationToken());

        apiClientMock.Verify(a => a.Delete(
            expectedUrl,
            It.Is<IReadOnlyDictionary<string, string>>(headers =>
                headers[Constants.RequestHeaders.UserId] == request.UserId
                && headers[Constants.RequestHeaders.UserDisplayName] == request.UserDisplayName)));
    }

    [Test, MoqAutoData]
    public async Task WhenDeletingProviderLocation_AndApiReturnsBadRequest_ThenThrowsInvalidOperationException(
        [Frozen] Mock<IApiClient> apiClientMock,
        DeleteProviderLocationCommand request,
        DeleteProviderLocationCommandHandler sut)
    {
        var expectedUrl = $"providers/{request.Ukprn}/locations/{request.Id}";
        apiClientMock.Setup(a => a.Delete(expectedUrl, It.IsAny<IReadOnlyDictionary<string, string>>()))
            .ReturnsAsync(HttpStatusCode.BadRequest);

        Func<Task> action = () => sut.Handle(request, new CancellationToken());

        await action.Should().ThrowAsync<InvalidOperationException>();
    }
}
