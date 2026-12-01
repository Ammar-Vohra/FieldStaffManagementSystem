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

        public AnalyticsService(IServiceTaskService serviceTaskService, IUserRepository userRepository)
        {
            _serviceTaskService = serviceTaskService;
            _userRepository = userRepository;
        }

        public async Task<TaskStatusAnalyticsResponseDto> GetTaskAnalyticsAsync(int roleId, int userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null || !user.IsActive || user.Role == null)
            {
                throw new UnauthorizedAccessException("User is not authorized.");
            }

            if (user.RoleId != roleId)
            {
                throw new UnauthorizedAccessException("Invalid user role.");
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

            if (roleName.Equals("FieldStaff", StringComparison.OrdinalIgnoreCase))
            {
                var result = await _serviceTaskService.GetMyTasksAsync(userId, parameters);

                tasks = result.Data;
            }

            else if (roleName.Equals("Admin", StringComparison.OrdinalIgnoreCase) || 
                roleName.Equals("Supervisor", StringComparison.OrdinalIgnoreCase))
            {
                var result = await _serviceTaskService.GetPagedServiceTasksAsync(parameters);

                tasks = result.Data;
            }

            else
            {
                throw new UnauthorizedAccessException("Unknown user role.");
            }

            var totalTasks = tasks.Count;

            var completedTasks = tasks.Count(t => t.TaskStatusName.Equals(
                    "Completed", StringComparison.OrdinalIgnoreCase));

            var pendingTasks = tasks.Count(t => t.TaskStatusName.Equals(
                    "Pending", StringComparison.OrdinalIgnoreCase));

            var inProgressTasks = tasks.Count(t => t.TaskStatusName.Equals(
                    "In Progress", StringComparison.OrdinalIgnoreCase));

            var overdueTasks = tasks.Count(t => t.TaskStatusName.Equals(
                    "Overdue", StringComparison.OrdinalIgnoreCase));

            var incompleteTasks = totalTasks - completedTasks;

            return new TaskStatusAnalyticsResponseDto
            {
                TotalTasks = totalTasks,
                CompletedTasks = completedTasks,
                IncompleteTasks = incompleteTasks,
                PendingTasks = pendingTasks,
                InProgressTasks = inProgressTasks,
                OverdueTasks = overdueTasks,
                CompletionRate = totalTasks == 0 ? 0 : Math.Round(
                    (decimal)completedTasks / totalTasks * 100, 2),
                OverdueRate = totalTasks == 0 ? 0 : Math.Round(
                    (decimal)overdueTasks / totalTasks * 100, 2),
                StatusDistribution = tasks.GroupBy(t => new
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
                    Percentage = totalTasks == 0 ? 0 : Math.Round(
                        (decimal)g.Count() / totalTasks * 100, 2)
                })
                .ToList()


            };

        }


    }
}
