
using FieldStaff.Application.Features.Chat.DTOs;
using FieldStaff.Application.Features.Chat.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FieldStaff.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatservice;
        private readonly ILogger<ChatController> _logger;

        public ChatController(
            IChatService chatService,
            ILogger<ChatController> logger)
        {
            _chatservice = chatService;
            _logger = logger;
        }

        // Create new conversation
        [HttpPost("conversations")]
        public async Task<IActionResult> CreateConversation()
        {
            var (roleId, userId) = GetUserClaims();

            if (roleId == null || userId == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid authentication token."
                });
            }

            var result = await _chatservice.CreateConversationAsync(
                userId.Value);

            return Ok(result);
        }

        // Get user's conversations
        [HttpGet("conversations")]
        public async Task<IActionResult> GetUserConversations()
        {
            var (roleId, userId) = GetUserClaims();

            if (roleId == null || userId == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid authentication token."
                });
            }

            var result = await _chatservice.GetUserConversationsAsync(
                userId.Value);

            return Ok(result);
        }

        // Get conversation details and message history
        [HttpGet("conversations/{conversationId:int}")]
        public async Task<IActionResult> GetConversationDetails(int conversationId)
        {
            var (roleId, userId) = GetUserClaims();

            if (roleId == null || userId == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid authentication token."
                });
            }

            var result = await _chatservice.GetConversationDetailsAsync(
                conversationId,
                userId.Value);

            if (result == null)
            {
                return NotFound(new
                {
                    message = "Conversation not found."
                });
            }

            return Ok(result);
        }

        // Send message
        [HttpPost]
        public async Task<IActionResult> SendMessage(ChatRequestDto request)
        {
            _logger.LogInformation(
                "Chat request received. ConversationId: {ConversationId}",
                request.ConversationId);

            var (roleId, userId) = GetUserClaims();

            if (roleId == null || userId == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid authentication token."
                });
            }

            var result = await _chatservice.SendMessageAsync(
                request,
                roleId.Value,
                userId.Value);

            return Ok(result);
        }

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
