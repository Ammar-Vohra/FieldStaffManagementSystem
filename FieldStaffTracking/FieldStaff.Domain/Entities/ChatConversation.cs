

using System.ComponentModel.DataAnnotations;

namespace FieldStaff.Domain.Entities
{
    public class ChatConversation : BaseEntity
    {
        [Required]
        public int ConversationId { get; set; }
        [Required]
        public int UserId { get; set; }
        [Required]
        public string Title { get; set; } = string.Empty;
        public User User { get; set; } = null!;
        public string? PendingOperationData { get; set; }
        public ICollection<ChatMessage> Messages { get; set; }
            = new List<ChatMessage>();

    }
}
