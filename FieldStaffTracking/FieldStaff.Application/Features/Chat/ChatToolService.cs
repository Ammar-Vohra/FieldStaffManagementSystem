using FieldStaff.Application.Features.Chat.Interfaces;
using FieldStaff.Application.Features.Chat.DTOs;
using FieldStaff.Application.Features.Dashboard.Interfaces;
using FieldStaff.Application.Features.ServiceTasks.Interfaces;
using FieldStaff.Application.Features.ServiceTasks.DTOs;
using FieldStaff.Application.Features.TaskStatuses.Interfaces;
using FieldStaff.Application.Features.Users.Interfaces;
using FieldStaff.Application.Features.Analytics.Interfaces;
using FieldStaff.Application.Features.Analytics.DTOs;

namespace FieldStaff.Application.Features.Chat
{
    public class ChatToolService : IChatToolService
    {
        private readonly IDashboardService _dashboardService;
        private readonly IServiceTaskService _serviceTaskService;
        private readonly ITaskStatusRepository _taskStatusRepository;
        private readonly IUserRepository _userRepository;
        private readonly IAnalyticsService _analyticsService;

        public ChatToolService(
            IDashboardService dashboardService,
            IServiceTaskService serviceTaskService,
            ITaskStatusRepository taskStatusRepository,
            IUserRepository userRepository,
            IAnalyticsService analyticsService)
        {
            _dashboardService = dashboardService;
            _serviceTaskService = serviceTaskService;
            _taskStatusRepository = taskStatusRepository;
            _userRepository = userRepository;
            _analyticsService = analyticsService;
        }

        public async Task<object?> GetDashboardSummaryAsync(
            int roleId,
            int userId)
        {
            return await _dashboardService.GetSummaryForRoleAsync(
                roleId,
                userId);
        }

        public async Task<object?> GetOverdueTasksAsync(
            int roleId,
            int userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null || !user.IsActive || user.Role == null)
                throw new UnauthorizedAccessException("User is not authorized.");

            var roleName = user.Role.RoleName;

            var overdueStatus = await _taskStatusRepository
                .GetByCodeAsync("OVERDUE");

            if (overdueStatus == null)
                return new { Message = "Overdue status was not found." };

            var parameters = new ServiceTaskQueryParameters
            {
                PageNumber = 1,
                PageSize = 100,
                TaskStatusId = overdueStatus.TaskStatusId,
                IsActive = true,
                SortBy = "scheduleddate",
                SortDirection = "asc"
            };

            if (roleName.Equals("FieldStaff", StringComparison.OrdinalIgnoreCase))
            {
                return (await _serviceTaskService.GetMyTasksAsync(userId, parameters)).Data;
            }

            if (roleName.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                return (await _serviceTaskService.GetPagedServiceTasksAsync(parameters)).Data;
            }

            if (roleName.Equals("Supervisor", StringComparison.OrdinalIgnoreCase))
            {
                return (await _serviceTaskService.GetPagedServiceTasksAsync(parameters)).Data;
            }

            throw new UnauthorizedAccessException("Unknown user role");
        }

        public async Task<object?> GetServiceTaskAsync(int roleId, int userId, string? search)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null || !user.IsActive || user.Role == null)
            {
                throw new UnauthorizedAccessException("User is not authorized.");
            }

            var roleName = user.Role.RoleName;

            var parameters = new ServiceTaskQueryParameters
            {
                PageNumber = 1,
                PageSize = 100,
                Search = search,
                IsActive = true,
                SortBy = "scheduleddate",
                SortDirection = "asc"
            };

            if (roleName.Equals("FieldStaff", StringComparison.OrdinalIgnoreCase))
            {
                return (await _serviceTaskService.GetMyTasksAsync(userId, parameters)).Data;
            }

            if (roleName.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                roleName.Equals("Supervisor", StringComparison.OrdinalIgnoreCase))
            {
                return (await _serviceTaskService.GetPagedServiceTasksAsync(parameters)).Data;
            }

            throw new UnauthorizedAccessException("Unknown user role");

        }



        public async Task<object?> GetStaffWorkloadAsync(int roleId, int userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null || !user.IsActive || user.Role == null)
                throw new UnauthorizedAccessException("User is not authorized.");

            var roleName = user.Role.RoleName;

            var statuses = await _taskStatusRepository.GetAllAsync();

            var pendingStatus = statuses.FirstOrDefault(s =>
               s.TaskStatusCode.Equals("PENDING", StringComparison.OrdinalIgnoreCase));

            var inProgressStatus = statuses.FirstOrDefault(s =>
                s.TaskStatusCode.Equals("IN_PROGRESS", StringComparison.OrdinalIgnoreCase));


            var overdueStatus = statuses.FirstOrDefault(s =>
                s.TaskStatusCode.Equals("OVERDUE", StringComparison.OrdinalIgnoreCase));

            var completedStatus = statuses.FirstOrDefault(s =>
                s.TaskStatusCode.Equals("COMPLETED", StringComparison.OrdinalIgnoreCase));

            var parameters = new ServiceTaskQueryParameters
            {
                PageNumber = 1, 
                PageSize = 100,
                IsActive = true,
                SortBy = "scheduleddate",
                SortDirection = "asc"
            };

            var taskResponse = roleName.Equals("FieldStaff", StringComparison.OrdinalIgnoreCase)
                ? await _serviceTaskService.GetMyTasksAsync(userId, parameters)
                : roleName.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                  roleName.Equals("Supervisor", StringComparison.OrdinalIgnoreCase)
                    ? await _serviceTaskService.GetPagedServiceTasksAsync(parameters)
                    : throw new UnauthorizedAccessException("Unknown user role");

            var tasks = taskResponse.Data.ToList();


            if (roleName.Equals("FieldStaff" , StringComparison.OrdinalIgnoreCase))
            {
                var ownTasks = tasks;

                return new StaffWorkloadResponseDto
                {
                    StaffId = userId,
                    StaffName = user.UserName,
                    TotalTasks = ownTasks.Count,
                    PendingTasks = pendingStatus == null ? 0 : ownTasks.Count(t => t.TaskStatusId == pendingStatus.TaskStatusId),
                    InProgressTasks = inProgressStatus == null ? 0 : ownTasks.Count(t => t.TaskStatusId == inProgressStatus.TaskStatusId),
                    OverdueTasks = overdueStatus == null ? 0 : ownTasks.Count(t => t.TaskStatusId == overdueStatus.TaskStatusId),
                    CompletedTasks = completedStatus == null ? 0 : ownTasks.Count(t => t.TaskStatusId == completedStatus.TaskStatusId),
                };
                
            }

            var allUsers = await _userRepository.GetAllAsync();

            var staffUsers = allUsers
                .Where(u => u.Role != null && u.Role.RoleName.Equals("FieldStaff", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var workload = staffUsers.Select(staff =>
            {
                var staffTasks = tasks
                    .Where(t => t.AssignedStaffId == staff.UserId)
                    .ToList();


                return new StaffWorkloadResponseDto
                {
                    StaffId = staff.UserId,
                    StaffName = staff.UserName,
                    TotalTasks = staffTasks.Count,
                    PendingTasks = pendingStatus == null ? 0 : staffTasks.Count(t => t.TaskStatusId == pendingStatus.TaskStatusId),
                    InProgressTasks = inProgressStatus == null ? 0 : staffTasks.Count(t => t.TaskStatusId == inProgressStatus.TaskStatusId),
                    OverdueTasks = overdueStatus == null ? 0 : staffTasks.Count(t => t.TaskStatusId == overdueStatus.TaskStatusId),
                    CompletedTasks = completedStatus == null ? 0 : staffTasks.Count(t => t.TaskStatusId == completedStatus.TaskStatusId),
                };
            }).ToList();

            return workload;    
        }

        public async Task<TaskStatusAnalyticsResponseDto> GetTaskAnalyticsAsync(int roleId, int userId)
        {
            return await _analyticsService.GetTaskAnalyticsAsync(roleId, userId);
        }

        public async Task<List<StaffAnalyticsDto>> GetStaffAnalyticsAsync(int roleId, int userId)
        {
            return await _analyticsService.GetStaffAnalyticsAsync(roleId, userId);
        }

    }
}