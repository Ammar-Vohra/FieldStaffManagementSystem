using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FieldStaff.Application.Features.Analytics.DTOs
{
    public class TaskStatusAnalyticsDto
    {
        public string StatusName { get; set; } = string.Empty;

        public string StatusCode { get; set; } = string.Empty;
        public int TaskCount { get; set; }
        public decimal Percentage { get; set; }
    }
}
