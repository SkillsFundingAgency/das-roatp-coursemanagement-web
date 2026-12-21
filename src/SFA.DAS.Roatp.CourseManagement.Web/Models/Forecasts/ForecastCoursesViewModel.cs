using SFA.DAS.Roatp.CourseManagement.Web.Models.ShortCourses;

namespace SFA.DAS.Roatp.CourseManagement.Web.Models.Forecasts;

public class ForecastCoursesViewModel : ShortCourseBaseViewModel
{
    public CourseLinksViewModel CourseLinks { get; set; }
    public BreadcrumbsViewModel Breadcrumbs { get; set; }
    public bool ShowSuccessBanner { get; set; } = false;
    public string SuccessCourseDisplayName { get; set; } = "";
}
