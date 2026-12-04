using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SFA.DAS.Roatp.CourseManagement.Application.ProviderStandards.Queries.GetAllProviderStandards;
using SFA.DAS.Roatp.CourseManagement.Domain.ApiModels;
using SFA.DAS.Roatp.CourseManagement.Domain.Models;
using SFA.DAS.Roatp.CourseManagement.Web.Common;
using SFA.DAS.Roatp.CourseManagement.Web.Controllers;
using SFA.DAS.Roatp.CourseManagement.Web.Factories;
using SFA.DAS.Roatp.CourseManagement.Web.Filters;
using SFA.DAS.Roatp.CourseManagement.Web.Infrastructure;
using SFA.DAS.Roatp.CourseManagement.Web.Models;
using SFA.DAS.Roatp.CourseManagement.Web.Models.AddAStandard;
using SFA.DAS.Roatp.CourseManagement.Web.Models.Shared;
using SFA.DAS.Roatp.CourseManagement.Web.Models.Standards;
using SFA.DAS.Roatp.CourseManagement.Web.UnitTests.TestHelpers;
using static System.String;

namespace SFA.DAS.Roatp.CourseManagement.Web.UnitTests.Controllers.StandardsControllerTests;

[TestFixture]
public class ViewStandardsTests
{
    private StandardsController _controller;
    private Mock<ILogger<StandardsController>> _logger;
    private Mock<IMediator> _mediator;
    private Mock<IBreadcrumbsViewModelFactory> _breadcrumbsFactoryMock;
    private readonly static string ReviewYourDetailsLink = Guid.NewGuid().ToString();
    private readonly static string GetStandardDetailsLink = Guid.NewGuid().ToString();
    private readonly static string GetConfirmRegulatedStandardLink = Guid.NewGuid().ToString();
    private readonly static string AddAStandardLink = Guid.NewGuid().ToString();

    [SetUp]
    public void Before_each_test()
    {
        _logger = new Mock<ILogger<StandardsController>>();

        var standard1 = new Standard
        {
            ProviderCourseId = 1,
            CourseName = "test1",
            Level = 1,
            ApprovalBody = "TestBody1",
            IsRegulatedForProvider = true
        };
        var standard2 = new Standard
        {
            ProviderCourseId = 2,
            CourseName = "test2",
            Level = 2,
            ApprovalBody = null,
            IsRegulatedForProvider = false
        };

        _mediator = new Mock<IMediator>();
        _mediator.Setup(x => x.Send(It.IsAny<GetAllProviderStandardsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new GetAllProviderStandardsQueryResult
            {
                Standards = [standard1, standard2]
            });

        _breadcrumbsFactoryMock = new Mock<IBreadcrumbsViewModelFactory>();
        _breadcrumbsFactoryMock
            .Setup(f => f.Create(It.IsAny<IUrlHelper>(), It.IsAny<BreadcrumbsViewModelFactoryModel>()))
            .Returns(new BreadcrumbsViewModel());

        _controller = new StandardsController(_mediator.Object, _logger.Object, _breadcrumbsFactoryMock.Object);
        _controller
            .AddDefaultContextWithUser()
            .AddUrlHelperMock()
            .AddUrlForRoute(RouteNames.GetStandardDetails, GetStandardDetailsLink)
            .AddUrlForRoute(RouteNames.GetConfirmRegulatedStandard, GetConfirmRegulatedStandardLink)
            .AddUrlForRoute(RouteNames.ReviewYourDetails, ReviewYourDetailsLink)
            .AddUrlForRoute(RouteNames.GetAddStandardSelectStandard, AddAStandardLink);
    }

    [Test]
    public void ViewStandards_ClearsStandardSessionModel()
    {
        var method = typeof(StandardsController).GetMethod(nameof(StandardsController.ViewStandards));
        method.Should().BeDecoratedWith<ClearSessionAttribute>();
        var clearSessionAttribute = method?.GetCustomAttributes(false).FirstOrDefault(att => att.GetType().Name == typeof(ClearSessionAttribute).Name);
        clearSessionAttribute.As<ClearSessionAttribute>().SessionKey.Should().Be(nameof(StandardSessionModel));
    }

    [Test]
    public async Task StandardsController_ViewStandards_ReturnsValidResponse()
    {
        var tempDataMock = new Mock<ITempDataDictionary>();
        _controller.TempData = tempDataMock.Object;
        object courseName = "Test Course";
        tempDataMock.Setup(t => t.TryGetValue(TempDataKeys.StandardDeletedBannerTempDataKey, out courseName));

        object isStandardAdded = true;
        tempDataMock.Setup(t => t.TryGetValue(TempDataKeys.ShowStandardAddBannerTempDataKey, out isStandardAdded));

        var result = await _controller.ViewStandards(new ViewStandardsRequestModel());

        var viewResult = result as ViewResult;
        viewResult.Should().NotBeNull();
        viewResult?.ViewName.Should().Contain("ViewStandards.cshtml");
        viewResult?.Model.Should().NotBeNull();
        var model = viewResult?.Model as StandardListViewModel;
        model.Should().NotBeNull();
        model!.Standards.Should().NotBeNull();
        model.Standards[0].StandardUrl.Should().Be(GetStandardDetailsLink);
        model.Standards[0].IsRegulatedForProvider.Should().BeTrue();
        model.Standards[0].ConfirmRegulatedStandardUrl.Should().Be(GetConfirmRegulatedStandardLink);
        model.Standards[^1].ConfirmRegulatedStandardUrl.Should().Be(Empty);
        model.ShowNotificationBannerDeleteStandard.Should().BeTrue();
        model.ShowNotificationBannerAddStandard.Should().Be((bool)isStandardAdded);
        model.Filters.Route.Should().Be(RouteNames.ViewStandards);
        tempDataMock.Verify(x => x.TryGetValue(TempDataKeys.StandardDeletedBannerTempDataKey, out courseName), Times.Once);
        tempDataMock.Verify(t => t.Remove(TempDataKeys.StandardDeletedBannerTempDataKey), Times.Once);
        object resposeAddTempDataValue = null;
        tempDataMock.Verify(x => x.TryGetValue(TempDataKeys.ShowStandardAddBannerTempDataKey, out resposeAddTempDataValue), Times.Once);
    }

    [Test]
    public async Task StandardsController_ViewStandards_ReturnsNoStandardData()
    {
        _mediator.Setup(x => x.Send(It.IsAny<GetAllProviderStandardsQuery>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(() => null);

        var result = await _controller.ViewStandards(new ViewStandardsRequestModel());

        var viewResult = result as ViewResult;
        viewResult.Should().NotBeNull();
        viewResult!.ViewName.Should().Contain("ViewStandards.cshtml");
        viewResult.Model.Should().NotBeNull();
        var model = viewResult.Model as StandardListViewModel;
        model.Should().NotBeNull();
        model!.Standards.Should().BeEmpty();
        _logger.Verify(x => x.Log(LogLevel.Information, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception>(), It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Exactly(2));
    }


    [Test]
    public async Task StandardsController_ViewStandards_Standards_Ordered_Alphabetically()
    {
        _logger = new Mock<ILogger<StandardsController>>();
        _breadcrumbsFactoryMock = new Mock<IBreadcrumbsViewModelFactory>();

        var standard1 = new Standard
        {
            ProviderCourseId = 1,
            CourseName = "a1",
            Level = 1,
            ApprovalBody = "TestBody1"
        };
        var standard2 = new Standard
        {
            ProviderCourseId = 2,
            CourseName = "a1",
            Level = 2,
            ApprovalBody = null
        };

        var standard3 = new Standard
        {
            ProviderCourseId = 2,
            CourseName = "c2",
            Level = 2,
            ApprovalBody = null
        };

        var standard4 = new Standard
        {
            ProviderCourseId = 2,
            CourseName = "d2",
            Level = 2,
            ApprovalBody = null
        };

        var unorderedStandardList = new List<Standard> { standard3, standard4, standard2, standard1 };

        _mediator = new Mock<IMediator>();
        _mediator.Setup(x => x.Send(It.IsAny<GetAllProviderStandardsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new GetAllProviderStandardsQueryResult
            {
                Standards = unorderedStandardList

            });

        _controller = new StandardsController(_mediator.Object, _logger.Object, _breadcrumbsFactoryMock.Object);
        _controller
            .AddDefaultContextWithUser()
            .AddUrlHelperMock()
            .AddUrlForRoute(RouteNames.GetStandardDetails, GetStandardDetailsLink)
            .AddUrlForRoute(RouteNames.GetConfirmRegulatedStandard, GetConfirmRegulatedStandardLink)
            .AddUrlForRoute(RouteNames.ReviewYourDetails, ReviewYourDetailsLink)
            .AddUrlForRoute(RouteNames.GetAddStandardSelectStandard, AddAStandardLink);

        var tempDataMock = new Mock<ITempDataDictionary>();
        _controller.TempData = tempDataMock.Object;

        var result = await _controller.ViewStandards(new ViewStandardsRequestModel());

        var viewResult = result as ViewResult;
        var model = viewResult.Model as StandardListViewModel;
        model.Standards.Should().BeInAscendingOrder(s => s.CourseDisplayName);
    }

    [Test]
    public async Task StandardsController_ViewStandards_ReturnsBreadcrumbs()
    {
        _mediator.Setup(x => x.Send(It.IsAny<GetAllProviderStandardsQuery>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new GetAllProviderStandardsQueryResult
                 {
                     Standards = []
                 });

        var expectedBreadcrumbs = new BreadcrumbsViewModel();
        expectedBreadcrumbs.Add(BreadcrumbNames.ProviderDashboard, "https://test/dashboard");
        expectedBreadcrumbs.Add(BreadcrumbNames.ManageYourCourses, "https://test/review-your-details");

        _breadcrumbsFactoryMock
            .Setup(f => f.Create(It.IsAny<IUrlHelper>(), It.IsAny<BreadcrumbsViewModelFactoryModel>()))
            .Returns(expectedBreadcrumbs);

        var tempDataMock = new Mock<ITempDataDictionary>();
        _controller.TempData = tempDataMock.Object;

        var result = await _controller.ViewStandards(new ViewStandardsRequestModel());

        var viewResult = result as ViewResult;
        var model = viewResult.Model as StandardListViewModel;

        model.Breadcrumbs.Should().BeEquivalentTo(expectedBreadcrumbs);
    }

    [Test]
    public async Task ViewStandards_RequestFundingClosingFilter_ReturnsFilteredCourses()
    {
        _breadcrumbsFactoryMock = new Mock<IBreadcrumbsViewModelFactory>();

        var requestModel = new ViewStandardsRequestModel
        {
            FundingStatus = [FundingStatus.FundingClosing]
        };

        _mediator.Setup(x => x.Send(It.IsAny<GetAllProviderStandardsQuery>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new GetAllProviderStandardsQueryResult
                 {
                     Standards = new List<Standard>()
                     {
                         new Standard
                         {
                            CourseName = "Funding closing course",
                            Level = 2,
                            LastDateStarts = DateTime.UtcNow.Date.AddDays(1)
                         },
                         new Standard
                         {
                            CourseName = "Funding closed course",
                            Level = 2,
                            LastDateStarts = DateTime.UtcNow.Date.AddDays(-1)
                         }
                     }
                 });

        var tempDataMock = new Mock<ITempDataDictionary>();
        _controller.TempData = tempDataMock.Object;

        var result = await _controller.ViewStandards(requestModel);

        var viewResult = result as ViewResult;
        var model = viewResult.Model as StandardListViewModel;

        var course = model!.FilteredCourses;
        course.Should().ContainSingle();
        course[0].CourseName.Should().Be("Funding closing course");
    }

    [Test]
    public async Task ViewStandards_RequestFundingClosedFilter_ReturnsFilteredCourses()
    {
        _breadcrumbsFactoryMock = new Mock<IBreadcrumbsViewModelFactory>();

        var requestModel = new ViewStandardsRequestModel
        {
            FundingStatus = [FundingStatus.FundingClosed]
        };

        _mediator.Setup(x => x.Send(It.IsAny<GetAllProviderStandardsQuery>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new GetAllProviderStandardsQueryResult
                 {
                     Standards = new List<Standard>()
                     {
                         new Standard
                         {
                            CourseName = "Funding closing course",
                            Level = 2,
                            LastDateStarts = DateTime.UtcNow.Date.AddDays(1)
                         },
                         new Standard
                         {
                            CourseName = "Funding closed course",
                            Level = 2,
                            LastDateStarts = DateTime.UtcNow.Date.AddDays(-1)
                         }
                     }
                 });

        var tempDataMock = new Mock<ITempDataDictionary>();
        _controller.TempData = tempDataMock.Object;

        var result = await _controller.ViewStandards(requestModel);

        var viewResult = result as ViewResult;
        var model = viewResult.Model as StandardListViewModel;

        var course = model!.FilteredCourses;
        course.Should().ContainSingle();
        course[0].CourseName.Should().Be("Funding closed course");
    }

    [Test]
    public async Task ViewStandards_RequestSearchTermFilter_ReturnsFilteredCourses()
    {
        _breadcrumbsFactoryMock = new Mock<IBreadcrumbsViewModelFactory>();

        var requestModel = new ViewStandardsRequestModel
        {
            SearchTerm = "Test"
        };

        _mediator.Setup(x => x.Send(It.IsAny<GetAllProviderStandardsQuery>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new GetAllProviderStandardsQueryResult
                 {
                     Standards = new List<Standard>()
                     {
                         new Standard
                         {
                            CourseName = "Test 1",
                            Level = 2,
                            LarsCode = "LARS1",
                            LastDateStarts = DateTime.UtcNow.Date.AddDays(-1)
                         },
                         new Standard
                         {
                            CourseName = "Course test",
                            Level = 2,
                            LarsCode = "LARS2",
                            LastDateStarts = DateTime.UtcNow.Date.AddDays(1)
                         },
                         new Standard
                         {
                            CourseName = "Course 1",
                            Level = 2,
                            LarsCode = "LARS3",
                            LastDateStarts = DateTime.UtcNow.Date.AddDays(1)
                         }
                     }
                 });

        var tempDataMock = new Mock<ITempDataDictionary>();
        _controller.TempData = tempDataMock.Object;

        var result = await _controller.ViewStandards(requestModel);

        var viewResult = result as ViewResult;
        var model = viewResult.Model as StandardListViewModel;

        var course = model!.FilteredCourses;
        course.Count.Should().Be(2);
    }

    [Test]
    public async Task ViewStandards_WhenMoreThanTenStandards_ReturnsFirstPageWithNextPageLink()
    {
        _mediator.Setup(x => x.Send(It.IsAny<GetAllProviderStandardsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetAllProviderStandardsQueryResult
            {
                Standards = CreateStandards(15)
            });

        _controller.TempData = new Mock<ITempDataDictionary>().Object;

        var result = await _controller.ViewStandards(new ViewStandardsRequestModel());

        var viewResult = result as ViewResult;
        var model = viewResult!.Model as StandardListViewModel;

        model!.FilteredCourses.Should().HaveCount(PaginationViewModel.DefaultPageSize);
        model.Pagination.PageNumber.Should().Be(1);
        model.Pagination.Pages.Should().Contain(page => page.Title == PaginationViewModel.NextPageTitle);
        model.Pagination.Pages.Should().NotContain(page => page.Title == PaginationViewModel.PreviousPageTitle);
    }

    [Test]
    public async Task ViewStandards_WhenPageNumberIsTwo_ReturnsSecondPageWithPreviousPageLink()
    {
        _mediator.Setup(x => x.Send(It.IsAny<GetAllProviderStandardsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetAllProviderStandardsQueryResult
            {
                Standards = CreateStandards(15)
            });

        _controller.TempData = new Mock<ITempDataDictionary>().Object;

        var result = await _controller.ViewStandards(new ViewStandardsRequestModel { PageNumber = 2 });

        var viewResult = result as ViewResult;
        var model = viewResult!.Model as StandardListViewModel;

        model!.FilteredCourses.Should().HaveCount(5);
        model.Pagination.PageNumber.Should().Be(2);
        model.Pagination.Pages.Should().Contain(page => page.Title == PaginationViewModel.PreviousPageTitle);
        model.Pagination.Pages.Should().NotContain(page => page.Title == PaginationViewModel.NextPageTitle);
    }

    [Test]
    public async Task ViewStandards_WhenThereAreTenStandards_DoesNotShowPagination()
    {
        _mediator.Setup(x => x.Send(It.IsAny<GetAllProviderStandardsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetAllProviderStandardsQueryResult
            {
                Standards = CreateStandards(10)
            });

        _controller.TempData = new Mock<ITempDataDictionary>().Object;

        var result = await _controller.ViewStandards(new ViewStandardsRequestModel());

        var viewResult = result as ViewResult;
        var model = viewResult!.Model as StandardListViewModel;

        model!.FilteredCourses.Should().HaveCount(10);
        model.Pagination.Pages.Should().BeEmpty();
    }

    private static List<Standard> CreateStandards(int count)
        => Enumerable.Range(1, count)
            .Select(i => new Standard
            {
                ProviderCourseId = i,
                CourseName = $"Course {i:D2}",
                Level = 2,
                LastDateStarts = DateTime.UtcNow.Date.AddDays(1)
            })
            .ToList();
}
