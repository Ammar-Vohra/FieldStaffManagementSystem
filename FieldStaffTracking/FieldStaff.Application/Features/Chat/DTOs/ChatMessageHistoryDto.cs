using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FieldStaff.Application.Features.Chat.DTOs
{
    public class ChatMessageHistoryDto
    {
        public int MessageId { get; set; }
        public string Sender { get; set; } = string.Empty;
        public string MessageContent { get; set; } = string.Empty;
        public ChatChartDto? Chart { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
