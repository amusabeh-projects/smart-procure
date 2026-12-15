using System.Net;
using SmartProcure.Application.Exceptions;
using Microsoft.AspNetCore.Http.Extensions;
using Newtonsoft.Json;
using NLog;
using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Domain.DTOs.Common;

namespace SmartProcure.API.Middleware
{
    public class ErrorHandlerMiddleware
    {
        private readonly RequestDelegate _next;
        public ErrorHandlerMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var localizationService = context.RequestServices.GetRequiredService<ILocalizationService>();
            string requestBody = await ReadRequestBody(context.Request);
            string requestUrl = context.Request.GetDisplayUrl();

            var logger = LogManager.GetCurrentClassLogger();

            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                var exceptionMessage = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                var stackTrace = ex.StackTrace;

                var log = new ExceptionLogDto
                {
                    Exception = exceptionMessage,
                    RequestBody = requestBody,
                    RequestUrl = requestUrl,
                    StackTrace = stackTrace,
                    ExceptionDate = DateTime.UtcNow
                };

                var logJson = JsonConvert.SerializeObject(log);

                logger.Error(logJson);
                var errorMessage = localizationService.GetLocalizedValue("ErrorOccurred");
                var result = ex is BadRequestException badRequestException ? new
                {
                    errorList = badRequestException.ErrorList,
                    errorMessage = badRequestException.ErrorMessage,
                    result = false
                }
                : new
                {
                    errorList = new List<string>(),
                    errorMessage,
                    result = false
                };

                context.Response.StatusCode = ex is BadRequestException exceptionForStatus ? (int)exceptionForStatus.StatusCode : (int)HttpStatusCode.InternalServerError;

                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(JsonConvert.SerializeObject(result));
            }
        }

        private async Task<string> ReadRequestBody(HttpRequest request)
        {
            string requestBody = string.Empty;

            request.EnableBuffering();

            using (StreamReader reader = new StreamReader(request.Body, leaveOpen: true))
            {
                requestBody = await reader.ReadToEndAsync();
            }

            request.Body.Position = 0;
            return requestBody;
        }
    }

    public static class ErrorHandlerExtension
    {
        public static IApplicationBuilder UseErrorHandler(this IApplicationBuilder app)
        {
            return app.UseMiddleware<ErrorHandlerMiddleware>();
        }
    }
}
