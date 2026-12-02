
using FieldStaff.Application.Features.Analytics.DTOs;
using FieldStaff.Application.Features.Analytics.Interfaces;
using FieldStaff.Application.Features.ServiceTasks.DTOs;
using FieldStaff.Application.Features.ServiceTasks.Interfaces;
using FieldStaff.Application.Features.Users.Interfaces;

namespace FieldStaff.Application.Features.Analytics
{
    public class AnalyticsService : IAnalyticsService
    {
        private readonly IServiceTaskService _serviceTaskService;
        private readonly IUserRepository _userRepository;

        public AnalyticsService(
            IServiceTaskService serviceTaskService,
            IUserRepository userRepository)
        {
            _serviceTaskService = serviceTaskService;
            _userRepository = userRepository;
        }

        public async Task<TaskStatusAnalyticsResponseDto> GetTaskAnalyticsAsync(
            int roleId,
            int userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null || !user.IsActive || user.Role == null)
            {
                throw new UnauthorizedAccessException(
                    "User is not authorized.");
            }

            if (user.RoleId != roleId)
            {
                throw new UnauthorizedAccessException(
                    "Invalid user role.");
            }

            var roleName = user.Role.RoleName;

            var parameters = new ServiceTaskQueryParameters
            {
                PageNumber = 1,
                PageSize = 100,
                IsActive = true,
                SortBy = "scheduleddate",
                SortDirection = "asc"
            };

            List<ServiceTaskResponseDto> tasks;

            if (roleName.Equals(
                "FieldStaff",
                StringComparison.OrdinalIgnoreCase))
            {
                var result = await _serviceTaskService.GetMyTasksAsync(
                    userId, parameters);

                tasks = result.Data;
            }
            else if (
                roleName.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                roleName.Equals("Supervisor", StringComparison.OrdinalIgnoreCase))
            {
                var result = await _serviceTaskService.GetPagedServiceTasksAsync(
                    parameters);

                tasks = result.Data;
            }
            else
            {
                throw new UnauthorizedAccessException(
                    "Unknown user role.");
            }

            var totalTasks = tasks.Count;

            var completedTasks = tasks.Count(t =>
                string.Equals(
                    t.TaskStatusName,
                    "Completed",
                    StringComparison.OrdinalIgnoreCase));

            var pendingTasks = tasks.Count(t =>
                string.Equals(
                    t.TaskStatusName,
                    "Pending",
                    StringComparison.OrdinalIgnoreCase));

            var inProgressTasks = tasks.Count(t =>
                string.Equals(
                    t.TaskStatusName,
                    "In Progress",
                    StringComparison.OrdinalIgnoreCase));

            var overdueTasks = tasks.Count(t =>
                string.Equals(
                    t.TaskStatusName,
                    "Overdue",
                    StringComparison.OrdinalIgnoreCase));

            var incompleteTasks = totalTasks - completedTasks;

            return new TaskStatusAnalyticsResponseDto
            {
                TotalTasks = totalTasks,
                CompletedTasks = completedTasks,
                IncompleteTasks = incompleteTasks,
                PendingTasks = pendingTasks,
                InProgressTasks = inProgressTasks,
                OverdueTasks = overdueTasks,

                CompletionRate = totalTasks == 0
                    ? 0
                    : Math.Round(
                        (decimal)completedTasks / totalTasks * 100, 2),

                OverdueRate = totalTasks == 0
                    ? 0
                    : Math.Round(
                        (decimal)overdueTasks / totalTasks * 100, 2),

                StatusDistribution = tasks
                    .GroupBy(t => new
                    {
                        t.TaskStatusName,
                        t.TaskStatusId
                    })
                    .Select(g => new TaskStatusAnalyticsDto
                    {
                        StatusName = g.Key.TaskStatusName,
                        StatusCode = g.Key.TaskStatusName.ToUpperInvariant()
                            .Replace(" ", "_"),
                        TaskCount = g.Count(),

                        Percentage = totalTasks == 0
                            ? 0
                            : Math.Round(
                                (decimal)g.Count() / totalTasks * 100, 2)
                    })
                    .ToList()
            };
        }

        public async Task<List<StaffAnalyticsDto>> GetStaffAnalyticsAsync(
            int roleId,
            int userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null || !user.IsActive || user.Role == null)
            {
                throw new UnauthorizedAccessException(
                    "User is not authorized.");
            }

            if (user.RoleId != roleId)
            {
                throw new UnauthorizedAccessException(
                    "Invalid user role.");
            }

            var roleName = user.Role.RoleName;

            // Only Admin and Supervisor can compare staff members.
            if (!roleName.Equals("Admin", StringComparison.OrdinalIgnoreCase) &&
                !roleName.Equals("Supervisor", StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException(
                    "You are not authorized to view staff analytics.");
            }

            // Retrieve active FieldStaff members.
            var allUsers = await _userRepository.GetAllAsync();

            var staffMembers = allUsers
                .Where(u =>
                    u.IsActive &&
                    !u.IsDeleted &&
                    u.Role != null &&
                    u.Role.RoleName.Equals(
                        "FieldStaff",
                        StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Retrieve active service tasks.
            var parameters = new ServiceTaskQueryParameters
            {
                PageNumber = 1,
                PageSize = 100,
                IsActive = true,
                SortBy = "scheduleddate",
                SortDirection = "asc"
            };

            var taskResult =
                await _serviceTaskService.GetPagedServiceTasksAsync(parameters);

            var tasks = taskResult.Data;

            var staffAnalytics = staffMembers.Select(staff =>
            {
                var staffTasks = tasks
                    .Where(t => t.AssignedStaffId == staff.UserId)
                    .ToList();

                var totalTasks = staffTasks.Count;

                var completedTasks = staffTasks.Count(t =>
                    string.Equals(
                        t.TaskStatusName,
                        "Completed",
                        StringComparison.OrdinalIgnoreCase));

                var pendingTasks = staffTasks.Count(t =>
                    string.Equals(
                        t.TaskStatusName,
                        "Pending",
                        StringComparison.OrdinalIgnoreCase));

                var inProgressTasks = staffTasks.Count(t =>
                    string.Equals(
                        t.TaskStatusName,
                        "In Progress",
                        StringComparison.OrdinalIgnoreCase));

                var overdueTasks = staffTasks.Count(t =>
                    string.Equals(
                        t.TaskStatusName,
                        "Overdue",
                        StringComparison.OrdinalIgnoreCase));

                return new StaffAnalyticsDto
                {
                    StaffId = staff.UserId,
                    StaffName = staff.UserName,

                    TotalTasks = totalTasks,
                    PendingTasks = pendingTasks,
                    InProgressTasks = inProgressTasks,
                    CompletedTasks = completedTasks,
                    OverdueTasks = overdueTasks,

                    CompletionRate = totalTasks == 0
                        ? 0
                        : Math.Round(
                            (decimal)completedTasks / totalTasks * 100, 2)
                };
            })
            .OrderByDescending(s => s.TotalTasks)
            .ToList();

            return staffAnalytics;
        }
    }
}
