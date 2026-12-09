using Microsoft.AspNetCore.Mvc;
using TicketDesk.Api.Exceptions;

namespace TicketDesk.Api.Middleware;

// ≈ @RestControllerAdvice + @ExceptionHandler, mais sous forme de middleware :
// un maillon du pipeline HTTP (≈ un Filter de servlet) qui entoure la suite.
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);   // ≈ chain.doFilter(request, response)
        }
        catch (Exception ex)
        {
            var (status, title) = ex switch   // déconstruction de tuple
            {
                NotFoundException => (StatusCodes.Status404NotFound, "Ressource introuvable"),
                BusinessRuleException => (StatusCodes.Status422UnprocessableEntity, "Règle métier violée"),
                _ => (StatusCodes.Status500InternalServerError, "Erreur interne")
            };

            if (status == 500)
                logger.LogError(ex, "Erreur non gérée");

            // ProblemDetails = format standard RFC 7807 (≈ ProblemDetail de Spring 6)
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = status == 500 ? null : ex.Message
            });
        }
    }
}
