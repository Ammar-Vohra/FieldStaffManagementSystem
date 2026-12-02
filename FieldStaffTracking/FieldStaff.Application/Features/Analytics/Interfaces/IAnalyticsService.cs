using FieldStaff.Application.Features.Analytics.DTOs;

namespace FieldStaff.Application.Features.Analytics.Interfaces
{
    public interface IAnalyticsService
    {
        Task<TaskStatusAnalyticsResponseDto> GetTaskAnalyticsAsync(int roleId, int userId);
        Task<List<StaffAnalyticsDto>> GetStaffAnalyticsAsync(int roleId, int userId);


    }
}
