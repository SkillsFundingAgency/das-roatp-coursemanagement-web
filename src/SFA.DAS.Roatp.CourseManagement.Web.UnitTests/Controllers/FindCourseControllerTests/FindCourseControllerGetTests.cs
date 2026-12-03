using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.CourseManagement.Application.ProviderStandards.Queries.GetProviderCourseDetails;
using SFA.DAS.Roatp.CourseManagement.Domain.ApiModels;
using SFA.DAS.Roatp.CourseManagement.Web.Controllers;
using SFA.DAS.Roatp.CourseManagement.Web.Infrastructure;
using SFA.DAS.Roatp.CourseManagement.Web.Infrastructure.Authorization;
using SFA.DAS.Roatp.CourseManagement.Web.UnitTests.TestHelpers;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.Roatp.CourseManagement.Web.UnitTests.Controllers.FindCourseControllerTests;

public class FindCourseControllerGetTests
{
    [Test, MoqAutoData]
    public async Task WhenCourseDetailsAreNotFound_ThenReturnsPageNotFoundView(
    [Frozen] Mock<IMediator> mediatorMock,
    [Greedy] FindCourseController sut,
    string larsCode)
    {
        sut.AddDefaultContextWithUser();

        mediatorMock
            .Setup(m => m.Send(
                It.IsAny<GetProviderCourseDetailsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => null);

        var result = await sut.RouteToCourseDetails(larsCode);

        result.As<ViewResult>().ViewName.Should().Be(ViewsPath.PageNotFoundPath);
    }

    [Test, MoqAutoData]
    public async Task WhenLearningTypeIsApprenticeship_ThenRedirectsToStandardDetails(
        [Frozen] Mock<IMediator> mediatorMock,
        [Greedy] FindCourseController sut,
        GetProviderCourseDetailsQueryResult courseDetails,
        string larsCode,
        int ukprn)
    {
        courseDetails.LearningType = LearningType.Apprenticeship;
        var user = new ClaimsPrincipal(new ClaimsIdentity(new Claim[] { new Claim(ProviderClaims.ProviderUkprn, ukprn.ToString()) }, "mock"));
        sut.AddDefaultContextWithUser();
        sut.ControllerContext = new ControllerContext()
        {
            HttpContext = new DefaultHttpContext() { User = user },
        };

        mediatorMock
            .Setup(m => m.Send(
                It.IsAny<GetProviderCourseDetailsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseDetails);

        var result = await sut.RouteToCourseDetails(larsCode);

        var redirect = result.As<RedirectToRouteResult>();
        redirect.RouteName.Should().Be(RouteNames.GetStandardDetails);
        redirect.RouteValues["ukprn"].Should().Be(ukprn);
        redirect.RouteValues["larscode"].Should().Be(larsCode);
    }

    [Test, MoqAutoData]
    public async Task WhenLearningTypeIsApprenticeshipUnit_ThenRedirectsToManageShortCourseDetails(
        [Frozen] Mock<IMediator> mediatorMock,
        [Greedy] FindCourseController sut,
        GetProviderCourseDetailsQueryResult courseDetails,
        string larsCode,
        int ukprn)
    {
        courseDetails.LearningType = LearningType.ApprenticeshipUnit;
        var user = new ClaimsPrincipal(new ClaimsIdentity(new Claim[] { new Claim(ProviderClaims.ProviderUkprn, ukprn.ToString()) }, "mock"));
        sut.AddDefaultContextWithUser();
        sut.ControllerContext = new ControllerContext()
        {
            HttpContext = new DefaultHttpContext() { User = user },
        };

        mediatorMock
            .Setup(m => m.Send(
                It.IsAny<GetProviderCourseDetailsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseDetails);

        var result = await sut.RouteToCourseDetails(larsCode);

        var redirect = result.As<RedirectToRouteResult>();
        redirect.RouteName.Should().Be(RouteNames.ManageShortCourseDetails);
        redirect.RouteValues["ukprn"].Should().Be(ukprn);
        redirect.RouteValues["learningType"].Should().Be(LearningType.ApprenticeshipUnit);
        redirect.RouteValues["larscode"].Should().Be(larsCode);
    }

    [Test, MoqAutoData]
    public async Task WhenLearningTypeIsUnsupported_ThenReturnsPageNotFoundView(
        [Frozen] Mock<IMediator> mediatorMock,
        [Greedy] FindCourseController sut,
        GetProviderCourseDetailsQueryResult courseDetails,
        string larsCode,
        int ukprn)
    {
        courseDetails.LearningType = (LearningType)999;
        var user = new ClaimsPrincipal(new ClaimsIdentity(new Claim[] { new Claim(ProviderClaims.ProviderUkprn, ukprn.ToString()) }, "mock"));
        sut.AddDefaultContextWithUser();
        sut.ControllerContext = new ControllerContext()
        {
            HttpContext = new DefaultHttpContext() { User = user },
        };

        mediatorMock
            .Setup(m => m.Send(
                It.IsAny<GetProviderCourseDetailsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseDetails);

        var result = await sut.RouteToCourseDetails(larsCode);

        result.As<ViewResult>().ViewName.Should().Be(ViewsPath.PageNotFoundPath);
    }
}
