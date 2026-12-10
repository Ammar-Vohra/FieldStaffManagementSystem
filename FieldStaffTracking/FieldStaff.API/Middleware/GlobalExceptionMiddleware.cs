
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FieldStaff.API.Middleware
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;
        private readonly IWebHostEnvironment _environment;

        public GlobalExceptionMiddleware(
            RequestDelegate next,
            ILogger<GlobalExceptionMiddleware> logger,
            IWebHostEnvironment environment)
        {
            _next = next;
            _logger = logger;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException)
                when (context.RequestAborted.IsCancellationRequested)
            {
                // The client disconnected or cancelled the request.
                _logger.LogInformation(
                    "Request was cancelled. Method: {Method}, Path: {Path}, TraceId: {TraceId}",
                    context.Request.Method,
                    context.Request.Path,
                    context.TraceIdentifier);

                throw;
            }
            catch (Exception ex)
            {
                if (context.Response.HasStarted)
                {
                    _logger.LogError(
                        ex,
                        "Exception occurred after response started. TraceId: {TraceId}",
                        context.TraceIdentifier);

                    throw;
                }

                var error = GetErrorDetails(ex);
                var traceId = Activity.Current?.Id
                              ?? context.TraceIdentifier;

                // Log complete technical details for developers.
                if (error.StatusCode >= 500)
                {
                    _logger.LogError(
                        ex,
                        "Server error {ErrorCode}. Method: {Method}, Path: {Path}, TraceId: {TraceId}",
                        error.ErrorCode,
                        context.Request.Method,
                        context.Request.Path,
                        traceId);
                }
                else
                {
                    _logger.LogWarning(
                        ex,
                        "Request error {ErrorCode}. Method: {Method}, Path: {Path}, TraceId: {TraceId}",
                        error.ErrorCode,
                        context.Request.Method,
                        context.Request.Path,
                        traceId);
                }

                context.Response.Clear();
                context.Response.StatusCode = error.StatusCode;
                context.Response.ContentType = "application/problem+json";

                var problem = new ProblemDetails
                {
                    Status = error.StatusCode,
                    Title = error.Title,
                    Detail = error.Detail,
                    Instance = context.Request.Path
                };

                problem.Extensions["success"] = false;
                problem.Extensions["errorCode"] = error.ErrorCode;
                problem.Extensions["traceId"] = traceId;

                await context.Response.WriteAsJsonAsync(
                    problem,
                    cancellationToken: context.RequestAborted);
            }
        }

        private static (
            int StatusCode,
            string Title,
            string Detail,
            string ErrorCode
        ) GetErrorDetails(Exception ex)
        {
            return ex switch
            {
                BadHttpRequestException =>
                    (400,
                    "Invalid Request",
                    "Your request could not be processed. Please check the submitted information.",
                    "INVALID_REQUEST"),

                UnauthorizedAccessException =>
                    (403,
                    "Access Denied",
                    "You don't have permission to perform this action.",
                    "ACCESS_DENIED"),

                KeyNotFoundException =>
                    (404,
                    "Not Found",
                    "The requested information could not be found. It may have been deleted or is no longer available.",
                    "RESOURCE_NOT_FOUND"),

                ArgumentException =>
                    (400,
                    "Invalid Information",
                    "Some of the information you provided is invalid. Please check and try again.",
                    "INVALID_ARGUMENT"),

                InvalidOperationException =>
                    (409,
                    "Operation Not Allowed",
                    "This operation cannot be completed in the current state.",
                    "INVALID_OPERATION"),

                TimeoutException =>
                    (504,
                    "Request Timeout",
                    "The request took too long to complete. Please try again.",
                    "REQUEST_TIMEOUT"),

                HttpRequestException =>
                    (502,
                    "Service Unavailable",
                    "A required service could not be reached. Please try again later.",
                    "EXTERNAL_SERVICE_ERROR"),

                _ =>
                    (500,
                    "Something Went Wrong",
                    "An unexpected error occurred. Please try again later. If the problem continues, contact support.",
                    "INTERNAL_SERVER_ERROR")
            };
        }
    }
}
