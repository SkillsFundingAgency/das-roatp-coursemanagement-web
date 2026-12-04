using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SFA.DAS.Roatp.CourseManagement.Application.ProviderStandards.Queries.GetAllProviderStandards;
using SFA.DAS.Roatp.CourseManagement.Application.ProviderStandards.Queries.GetProviderCourseDetails;
using SFA.DAS.Roatp.CourseManagement.Domain.Models.Constants;
using SFA.DAS.Roatp.CourseManagement.Web.Common;
using SFA.DAS.Roatp.CourseManagement.Web.Factories;
using SFA.DAS.Roatp.CourseManagement.Web.Filters;
using SFA.DAS.Roatp.CourseManagement.Web.Infrastructure;
using SFA.DAS.Roatp.CourseManagement.Web.Models;
using SFA.DAS.Roatp.CourseManagement.Web.Models.AddAStandard;
using SFA.DAS.Roatp.CourseManagement.Web.Models.Shared;
using SFA.DAS.Roatp.CourseManagement.Web.Models.Standards;
using SFA.DAS.Roatp.CourseManagement.Web.Services;

namespace SFA.DAS.Roatp.CourseManagement.Web.Controllers;

[AuthorizeCourseType(CourseType.Apprenticeship)]
[Route("{ukprn}/standards")]
public class StandardsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<StandardsController> _logger;
    private readonly IBreadcrumbsViewModelFactory _breadcrumbsFactory;
    public StandardsController(IMediator mediator, ILogger<StandardsController> logger, IBreadcrumbsViewModelFactory breadcrumbsFactory)
    {
        _logger = logger;
        _mediator = mediator;
        _breadcrumbsFactory = breadcrumbsFactory;
    }

    [HttpGet(Name = RouteNames.ViewStandards)]
    [ClearSession(nameof(StandardSessionModel))]
    public async Task<IActionResult> ViewStandards(ViewStandardsRequestModel requestModel)
    {
        _logger.LogInformation("Getting standards for {Ukprn}", Ukprn);

        var result = await _mediator.Send(new GetAllProviderStandardsQuery(Ukprn, CourseType.Apprenticeship));

        var model = new StandardListViewModel
        {
            AddAStandardLink = Url.RouteUrl(RouteNames.GetAddStandardSelectStandard, new { Ukprn })
        };

        if (result == null)
        {
            _logger.LogInformation("Standards data not found for {Ukprn}", Ukprn);
            return View("~/Views/Standards/ViewStandards.cshtml", model);
        }

        model.Standards = result.Standards.Select(c => (StandardViewModel)c).OrderBy(c => c.CourseDisplayName).ToList();

        foreach (var standard in model.Standards)
        {
            standard.StandardUrl = Url.RouteUrl(RouteNames.GetStandardDetails, new { Ukprn, larsCode = standard.LarsCode });
            standard.ConfirmRegulatedStandardUrl = standard.IsApprovalPending ? Url.RouteUrl(RouteNames.GetConfirmRegulatedStandard, new { Ukprn, standard.LarsCode }) : string.Empty;
        }

        TempData.TryGetValue(TempDataKeys.StandardDeletedBannerTempDataKey, out var standardDeletedBannerData);
        if (standardDeletedBannerData != null)
        {
            model.ShowNotificationBannerDeleteStandard = true;
            model.Banner.CourseName = standardDeletedBannerData.ToString();
            TempData.Remove(TempDataKeys.StandardDeletedBannerTempDataKey);
        }

        TempData.TryGetValue(TempDataKeys.ShowStandardAddBannerTempDataKey, out var showStandardAddBanner);
        if (showStandardAddBanner != null)
        {
            model.ShowNotificationBannerAddStandard = true;
        }

        model.Filters = ViewStandardsFilterBuilder.CreateFiltersViewModel(requestModel, Ukprn, Url);

        model.FilteredCourses = ViewStandardsFilterBuilder.ApplyFilters(model.Standards, requestModel).OrderBy(
                course => course.CourseDisplayName).ToList();

        model.SetCourseValues();

        ApplyPagination(model, model.FilteredCourses, requestModel);

        var breadcrumbModel = new BreadcrumbsViewModelFactoryModel
        {
            Ukprn = Ukprn,
            BreadcrumbNames =
            [
                BreadcrumbNames.ProviderDashboard,
                BreadcrumbNames.ManageYourCourses
            ]
        };
        model.Breadcrumbs = _breadcrumbsFactory.Create(Url, breadcrumbModel);

        return View("~/Views/Standards/ViewStandards.cshtml", model);
    }

    [HttpGet("{larsCode}", Name = RouteNames.GetStandardDetails)]
    [CheckCourseType(CourseType.Apprenticeship)]
    [ClearSession(nameof(EditLocationOptionsSessionModel))]
    public async Task<IActionResult> ViewStandard(string larsCode)
    {
        _logger.LogInformation("Getting Course details for ukprn {Ukprn} LarsCode {LarsCode}", Ukprn, larsCode);

        var result = await _mediator.Send(new GetProviderCourseDetailsQuery(Ukprn, larsCode));

        if (result == null)
        {
            throw new InvalidOperationException();
        }

        var standardDetails = result;

        var model = (StandardDetailsViewModel)standardDetails;
        model.BackUrl = Url.RouteUrl(RouteNames.ViewStandards, new { ukprn = Ukprn });
        model.DeleteStandardUrl = Url.RouteUrl(RouteNames.GetConfirmDeleteStandard, new { ukprn = Ukprn, larsCode });

        model.EditContactDetailsUrl = Url.RouteUrl(RouteNames.GetCourseContactDetails, new { Ukprn, larsCode });
        model.EditLocationOptionUrl = Url.RouteUrl(RouteNames.GetLocationOption, new { Ukprn, larsCode });
        model.EditTrainingLocationsUrl = Url.RouteUrl(RouteNames.GetProviderCourseLocations, new { Ukprn, larsCode });

        model.EditProviderCourseRegionsUrl = model.SubRegionCourseLocations.Any() ? Url.RouteUrl(RouteNames.GetStandardSubRegions, new { Ukprn, larsCode }) : string.Empty;

        model.EditTrainingLocationsUrl = Url.RouteUrl(RouteNames.GetProviderCourseLocations, new { Ukprn, larsCode });

        var breadcrumbModel = new BreadcrumbsViewModelFactoryModel
        {
            Ukprn = Ukprn,
            BreadcrumbNames =
            [
                BreadcrumbNames.ProviderDashboard,
                BreadcrumbNames.ManageYourCourses,
                BreadcrumbNames.ManageApprenticeships
            ]
        };
        model.Breadcrumbs = _breadcrumbsFactory.Create(Url, breadcrumbModel);

        return View("~/Views/Standards/ViewStandardDetails.cshtml", model);
    }

    private void ApplyPagination(
        StandardListViewModel viewModel,
        List<StandardViewModel> filteredCourses,
        ViewStandardsRequestModel requestModel)
    {
        var (pagedItems, totalCount, pagination) = PaginationHelper.Paginate(
            filteredCourses,
            requestModel.PageNumber,
            Url,
            RouteNames.ViewStandards,
            requestModel.ToQueryString(),
            ViewStandardsFilterBuilder.ViewStandardsFilterResultsFragment);

        viewModel.FilteredCourseCount = totalCount;
        viewModel.FilteredCourses = pagedItems
            .Select(course => course)
            .ToList();
        viewModel.Pagination = pagination;
    }
}
