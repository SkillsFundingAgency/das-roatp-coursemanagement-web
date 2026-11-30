using SFA.DAS.Roatp.CourseManagement.Application.ProviderStandards.Queries.GetProviderCourseDetails;

namespace SFA.DAS.Roatp.CourseManagement.Web.Models.Standards
{
    public class ConfirmDeleteStandardViewModel
    {
        public StandardInformationViewModel StandardInformation { get; set; }
        public string CourseDisplayName { get; set; } = string.Empty;
        public string CancelLink { get; set; }

        public static implicit operator ConfirmDeleteStandardViewModel(GetProviderCourseDetailsQueryResult source)
            => new ConfirmDeleteStandardViewModel
            {
                StandardInformation = (StandardInformationViewModel)source
            };
    }
}
