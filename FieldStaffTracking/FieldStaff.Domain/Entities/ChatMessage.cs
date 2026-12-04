using System.ComponentModel.DataAnnotations;

namespace FieldStaff.Domain.Entities
{
    public class ChatMessage : BaseEntity
    {
        [Required]
        public int MessageId { get; set; }
        [Required]
        public int ConversationId { get; set; }
        [Required]
        public string Sender { get; set; } = string.Empty;
        [Required]
        public string MessageContent { get; set; } = string.Empty;
        public string? ChartData { get; set; }
        public string? MetaData { get; set; }
        public ChatConversation Conversation { get; set; } = null!;
    }
}
