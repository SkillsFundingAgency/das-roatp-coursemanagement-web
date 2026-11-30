using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.CourseManagement.Application.ProviderStandards.Queries.GetProviderCourseDetails;
using SFA.DAS.Roatp.CourseManagement.Web.Controllers;
using SFA.DAS.Roatp.CourseManagement.Web.Infrastructure;
using SFA.DAS.Roatp.CourseManagement.Web.Models.Standards;
using SFA.DAS.Roatp.CourseManagement.Web.UnitTests.TestHelpers;

namespace SFA.DAS.Roatp.CourseManagement.Web.UnitTests.Controllers.ProviderCourseDeleteControllerTests
{
    [TestFixture]
    public class ProviderCourseDeleteControllerGetTests
    {
        private Mock<IMediator> _mediatorMock;
        private ProviderCourseDeleteController _sut;
        readonly string cancelLink = "http://test";

        [SetUp]
        public void Before_Each_Test()
        {
            _mediatorMock = new Mock<IMediator>();

            _sut = new ProviderCourseDeleteController(_mediatorMock.Object, Mock.Of<ILogger<ProviderCourseDeleteController>>());
            _sut.AddDefaultContextWithUser()
               .AddUrlHelperMock()
               .AddUrlForRoute(RouteNames.GetStandardDetails, cancelLink);
        }

        [Test, AutoData]
        public async Task Get_ValidRequest_ReturnsView(
            GetProviderCourseDetailsQueryResult getStandardDetailsQueryResult,
            string larsCode)
        {
            _mediatorMock
                .Setup(m => m.Send(It.Is<GetProviderCourseDetailsQuery>(q => q.LarsCode == larsCode), It.IsAny<CancellationToken>()))
                .ReturnsAsync(getStandardDetailsQueryResult);

            var result = await _sut.GetProviderCourse(larsCode);

            _mediatorMock.Verify(m => m.Send(It.IsAny<GetProviderCourseDetailsQuery>(), It.IsAny<CancellationToken>()), Times.Once);

            var viewResult = result as ViewResult;
            viewResult.Should().NotBeNull();
            var model = viewResult!.Model as ConfirmDeleteStandardViewModel;
            model.Should().NotBeNull();
            model.CancelLink.Should().Be(cancelLink);
        }

        [Test, AutoData]
        public async Task Get_StandardNotPresentAgainstProvider_RedirectsToPageNotFound(
            string larsCode)
        {
            _mediatorMock
                .Setup(m => m.Send(It.Is<GetProviderCourseDetailsQuery>(q => q.LarsCode == larsCode), It.IsAny<CancellationToken>()))
                .ReturnsAsync((GetProviderCourseDetailsQueryResult)null);

            var result = await _sut.GetProviderCourse(larsCode);

            _mediatorMock.Verify(m => m.Send(It.IsAny<GetProviderCourseDetailsQuery>(), It.IsAny<CancellationToken>()), Times.Once);

            var viewResult = result as ViewResult;
            viewResult.Should().NotBeNull();
            viewResult!.ViewName.Should().Be(ViewsPath.PageNotFoundPath);
        }
    }
}
