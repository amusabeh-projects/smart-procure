using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;

namespace SmartProcure.API.Errors;

/// <summary>Maps exceptions to RFC 9457 ProblemDetails. Never leaks stack traces or tenant details.</summary>
public sealed class ProblemExceptionHandler(IProblemDetailsService problemDetails, ILogger<ProblemExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        (int Status, string Title, Dictionary<string, object?>? Extensions) mapped = exception switch
        {
            ValidationException v => (StatusCodes.Status400BadRequest, "Validation failed",
                new Dictionary<string, object?> { ["errors"] = v.Errors.GroupBy(e => e.PropertyName).ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()) }),
            DomainException d => (StatusCodes.Status422UnprocessableEntity, d.Message,
                new Dictionary<string, object?> { ["code"] = d.Code }),
            ForbiddenException f => (StatusCodes.Status403Forbidden, f.Message,
                new Dictionary<string, object?> { ["code"] = f.Code }),
            DbUpdateConcurrencyException => (StatusCodes.Status412PreconditionFailed, "The record was changed by someone else. Reload and try again.", null),
            // A cross-tenant attempt is answered like a missing record, so tenant existence is not revealed.
            TenantViolationException => (StatusCodes.Status404NotFound, "Not found", null),
            TenantNotResolvedException => (StatusCodes.Status401Unauthorized, "Unauthorized", null),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.", null),
        };
        var (status, title, extensions) = mapped;

        if (status >= 500 || exception is TenantViolationException)
        {
            logger.LogError(exception, "Request failed with {Status}", status);
        }

        http.Response.StatusCode = status;
        var details = new ProblemDetails { Status = status, Title = title };
        if (extensions is not null)
        {
            foreach (var (key, value) in extensions) details.Extensions[key] = value;
        }

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = details, Exception = exception });
    }
}
