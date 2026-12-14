using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;

namespace SFA.DAS.Roatp.CourseManagement.Domain.Interfaces
{
    public interface IApiClient
    {
        Task<T> Get<T>(string uri);
        Task<HttpStatusCode> Post<T>(string uri, T model);
        Task<HttpStatusCode> Delete(string uri);
        Task<HttpStatusCode> Delete(string uri, IReadOnlyDictionary<string, string> headers);
    }
}
