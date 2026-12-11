using FieldStaff.Application.Features.Analytics.DTOs;
using FieldStaff.Application.Features.ServiceTasks.DTOs;

namespace FieldStaff.Application.Features.Chat.Interfaces
{
    public interface IChatToolService
    {
        Task<object?> GetDashboardSummaryAsync(int roleId, int userId);
        Task<object?> GetOverdueTasksAsync(int roleId, int userId);

        Task<object?> GetServiceTaskAsync(int roleId, int userId, string? search);

        Task<object?> GetStaffWorkloadAsync(int roleId, int userId);

        Task<TaskStatusAnalyticsResponseDto> GetTaskAnalyticsAsync(int roleId, int userId);
        Task<List<StaffAnalyticsDto>> GetStaffAnalyticsAsync(int roleId, int userId);
        Task<object?> GetTaskStatusAsync();
        Task<object?> GetCustomerAsync();
        Task<object?> GetFieldStaffAsync();
        Task<object?> GetTaskPriorityAsync();
        Task<object?> CreateServiceTaskAsync(CreateServiceTaskRequestDto request);







    }
}
