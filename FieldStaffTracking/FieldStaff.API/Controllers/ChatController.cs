
using FieldStaff.Application.Features.Chat.DTOs;
using FieldStaff.Application.Features.Chat.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;

namespace FieldStaff.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatservice;

        public ChatController(IChatService chatService)
        {
            _chatservice = chatService;
        }

        // Existing non-streaming endpoint
        [HttpPost]
        public async Task<IActionResult> SendMessage(
            [FromBody] ChatRequestDto request)
        {
            var (roleId, userId) = GetUserClaims();

            if (roleId == null || userId == null)
                return Unauthorized(new
                {
                    message = "Invalid authentication token."
                });

            var result = await _chatservice.SendMessageAsync(
                request, roleId.Value, userId.Value);

            return Ok(result);
        }

        // New streaming endpoint
        //[HttpPost("stream")]
        //public async Task StreamMessage(
        //    [FromBody] ChatRequestDto request)
        //{
        //    var (roleId, userId) = GetUserClaims();

        //    if (roleId == null || userId == null)
        //    {
        //        Response.StatusCode = StatusCodes.Status401Unauthorized;
        //        await Response.WriteAsJsonAsync(new
        //        {
        //            message = "Invalid authentication token."
        //        });
        //        return;
        //    }

        //    var cancellationToken = HttpContext.RequestAborted;

        //    Response.StatusCode = StatusCodes.Status200OK;
        //    Response.ContentType = "text/event-stream";
        //    Response.Headers.Append("Cache-Control", "no-cache");
        //    Response.Headers.Append("X-Accel-Buffering", "no");

        //    try
        //    {
        //        var result = await _chatservice.SendMessageStreamingAsync(
        //            request,
        //            roleId.Value,
        //            userId.Value,
        //            async chunk =>
        //            {
        //                var payload = JsonSerializer.Serialize(new
        //                {
        //                    type = "content",
        //                    content = chunk
        //                });

        //                await Response.WriteAsync(
        //                    $"data: {payload}\n\n",
        //                    cancellationToken);

        //                await Response.Body.FlushAsync(cancellationToken);
        //            });

        //        // Send chart and completion information
        //        var completePayload = JsonSerializer.Serialize(new
        //        {
        //            type = "complete",
        //            chart = result.Chart
        //        });

        //        await Response.WriteAsync(
        //            $"data: {completePayload}\n\n",
        //            cancellationToken);

        //        await Response.WriteAsync(
        //            "data: [DONE]\n\n",
        //            cancellationToken);

        //        await Response.Body.FlushAsync(cancellationToken);
        //    }
        //    catch (OperationCanceledException)
        //        when (cancellationToken.IsCancellationRequested)
        //    {
        //        // Client disconnected; stop streaming.
        //    }
        //    catch (Exception)
        //    {
        //        if (Response.HasStarted)
        //        {
        //            var errorPayload = JsonSerializer.Serialize(new
        //            {
        //                type = "error",
        //                message = "An error occurred while generating the response."
        //            });

        //            await Response.WriteAsync(
        //                $"data: {errorPayload}\n\n");

        //            await Response.Body.FlushAsync();
        //        }
        //        else
        //        {
        //            Response.StatusCode =
        //                StatusCodes.Status500InternalServerError;

        //            await Response.WriteAsJsonAsync(new
        //            {
        //                message = "An error occurred while processing your request."
        //            });
        //        }
        //    }
        //}

        private (int? RoleId, int? UserId) GetUserClaims()
        {
            var roleIdClaim =
                User.FindFirst("RoleId") ??
                User.FindFirst("roleId");

            var userIdClaim =
                User.FindFirst(ClaimTypes.NameIdentifier) ??
                User.FindFirst("UserId") ??
                User.FindFirst("userId");

            int? roleId = int.TryParse(roleIdClaim?.Value, out var r)
                ? r
                : null;

            int? userId = int.TryParse(userIdClaim?.Value, out var u)
                ? u
                : null;

            return (roleId, userId);
        }
    }
}
