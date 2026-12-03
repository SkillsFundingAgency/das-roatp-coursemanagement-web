using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using SFA.DAS.Roatp.CourseManagement.Application.ProviderStandards.Queries.GetProviderCourseDetails;
using SFA.DAS.Roatp.CourseManagement.Domain.ApiModels;
using SFA.DAS.Roatp.CourseManagement.Web.Infrastructure;

namespace SFA.DAS.Roatp.CourseManagement.Web.Controllers;

[Route("{ukprn}/find-course/{larscode}")]
public class FindCourseController(IMediator _mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> RouteToCourseDetails(string larscode)
    {
        var courseDetails = await _mediator.Send(new GetProviderCourseDetailsQuery(Ukprn, larscode));

        if (courseDetails == null)
        {
            return View(ViewsPath.PageNotFoundPath);
        }

        return courseDetails.LearningType switch
        {
            LearningType.Apprenticeship =>
                RedirectToRoute(RouteNames.GetStandardDetails, new
                {
                    ukprn = Ukprn,
                    larscode
                }),

            LearningType.ApprenticeshipUnit =>
                RedirectToRoute(RouteNames.ManageShortCourseDetails, new
                {
                    ukprn = Ukprn,
                    learningType = courseDetails.LearningType,
                    larscode
                }),

            _ => View(ViewsPath.PageNotFoundPath)
        };
    }
}
