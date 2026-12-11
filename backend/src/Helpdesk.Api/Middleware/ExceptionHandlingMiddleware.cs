using System.Text.Json;
using FluentValidation;
using Helpdesk.Application.Exceptions;
using Helpdesk.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Middleware;

/// <summary>
/// Atrapa las excepciones de toda la API y las convierte en respuestas JSON uniformes (ProblemDetails).
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception ex)
    {
        var problem = new ProblemDetails
        {
            Instance = context.Request.Path
        };

        switch (ex)
        {
            case ValidationException validation:
                problem.Status = StatusCodes.Status400BadRequest;
                problem.Title = "Los datos enviados no son válidos.";
                problem.Extensions["errors"] = validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
                _logger.LogWarning("Validación fallida en {Path}: {Errors}",
                    context.Request.Path, validation.Message);
                break;

            case NotFoundException notFound:
                problem.Status = StatusCodes.Status404NotFound;
                problem.Title = notFound.Message;
                _logger.LogWarning("No encontrado en {Path}: {Message}", context.Request.Path, notFound.Message);
                break;

            case UnauthorizedException unauthorized:
                problem.Status = StatusCodes.Status401Unauthorized;
                problem.Title = unauthorized.Message;
                break;

            case DomainException domain:
                problem.Status = StatusCodes.Status409Conflict;
                problem.Title = domain.Message;
                _logger.LogWarning("Regla de negocio violada en {Path}: {Message}",
                    context.Request.Path, domain.Message);
                break;

            default:
                problem.Status = StatusCodes.Status500InternalServerError;
                problem.Title = "Ocurrió un error inesperado. Inténtalo nuevamente.";
                _logger.LogError(ex, "Error no controlado en {Path}", context.Request.Path);
                break;
        }

        problem.Extensions["traceId"] = context.TraceIdentifier;

        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.StatusCode = problem.Status!.Value;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
}