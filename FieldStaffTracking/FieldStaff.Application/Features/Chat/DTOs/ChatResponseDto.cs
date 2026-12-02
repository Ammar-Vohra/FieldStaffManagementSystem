using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FieldStaff.Application.Features.Chat.DTOs
{
    public class ChatResponseDto
    {
        public string Reply { get; set; } = string.Empty;
        public ChatChartDto? Chart { get; set; }
    }
}
