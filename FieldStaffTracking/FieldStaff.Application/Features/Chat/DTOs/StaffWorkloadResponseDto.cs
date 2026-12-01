

namespace FieldStaff.Application.Features.Chat.DTOs
{
    public class StaffWorkloadResponseDto
    {
        public int StaffId { get; set; }
        public string StaffName { get; set; } = string.Empty;
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int PendingTasks { get; set; }
        public int InProgressTasks { get; set; }
        public int OverdueTasks { get; set; }


    }
}
