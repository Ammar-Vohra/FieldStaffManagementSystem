using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FieldStaff.Application.Features.Analytics.DTOs
{
    public class StaffAnalyticsDto
    {
        public int StaffId { get; set; }

        public string StaffName { get; set; } = string.Empty;

        public int TotalTasks { get; set; }

        public int PendingTasks { get; set; }

        public int InProgressTasks { get; set; }

        public int CompletedTasks { get; set; }

        public int OverdueTasks { get; set; }

        public decimal CompletionRate { get; set; }
    }
}
