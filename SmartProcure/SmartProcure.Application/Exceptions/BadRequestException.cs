using System.Net;

namespace SmartProcure.Application.Exceptions
{
    public class BadRequestException : Exception
    {
        public BadRequestException(HttpStatusCode statusCode, List<string> errorList, string errorMessage)
        {
            StatusCode = statusCode;
            ErrorList = errorList;
            ErrorMessage = errorMessage;
        }

        public BadRequestException(HttpStatusCode statusCode)
        {
            StatusCode = statusCode;
            ErrorList = new List<string>();
            ErrorMessage = string.Empty;
        }

        public HttpStatusCode StatusCode { get; set; }
        public List<string> ErrorList { get; set; }
        public string ErrorMessage { get; set; }
    }
}
