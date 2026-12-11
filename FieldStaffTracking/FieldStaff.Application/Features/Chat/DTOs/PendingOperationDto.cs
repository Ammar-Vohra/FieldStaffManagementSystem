namespace FieldStaff.Application.Features.Chat.DTOs
{
    public class PendingOperationDto
    {
        public string Operation { get; set; } = string.Empty;

        public string State { get; set; } = string.Empty;

        public CreateServiceTaskDraftDto Data { get; set; } = new();
    }

    public class CreateServiceTaskDraftDto
    {
        public string? Title { get; set; }

        public string? Description { get; set; }

        public int? AssignedStaffId { get; set; }

        public string? AssignedStaffName { get; set; }

        public int? CustomerId { get; set; }

        public string? CustomerName { get; set; }

        public int? TaskStatusId { get; set; }

        public string? TaskStatusName { get; set; }

        public int? TaskPriorityId { get; set; }

        public string? TaskPriorityName { get; set; }

        public DateTime? ScheduledDate { get; set; }
    }
}