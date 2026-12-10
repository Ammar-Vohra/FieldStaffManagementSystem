using FieldStaff.Application.Features.Analytics.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;


namespace FieldStaff.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AnalyticsController : ControllerBase
    {
        private readonly IAnalyticsService _analyticsService;
        public AnalyticsController(IAnalyticsService analyticsService)
        {
            _analyticsService = analyticsService;
        }

        [HttpGet("task-analytics")]
        public async Task<IActionResult> GetTaskAnalytics()
        {
            var (roleId, userId) = GetUserClaims();
            
            if (roleId == null || userId == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid auhentication token."
                });
            }

            try
            {
                var result = await _analyticsService.GetTaskAnalyticsAsync(roleId.Value, userId.Value);

                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid();
            }
        }


        [HttpGet("staff-analytics")]
        public async Task<IActionResult> GetStaffAnalytics()
        {
            var (roleId, userId) = GetUserClaims();

            if (roleId == null || userId == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid authentication token."
                });
            }

            try
            {
                var result = await _analyticsService.GetStaffAnalyticsAsync(
                    roleId.Value,
                    userId.Value);

                return Ok(result);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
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
