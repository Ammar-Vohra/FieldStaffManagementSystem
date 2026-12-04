using FieldStaff.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FieldStaff.Application.Features.Chat.Interfaces
{
    public interface IChatRepository
    {

        // conversation 
        Task<ChatConversation> CreateConversationAsync(ChatConversation conversation);
        Task<ChatConversation?> GetConversationByIdAsync(int conversationId, int userId);
        Task<List<ChatConversation>> GetUserConversationsAsync(int userId);

        // messages
        Task<List<ChatMessage>> GetConversationMessagesAsync(int conversationId, int userId);
        Task<ChatMessage> CreateMessageAsync(ChatMessage message);
        Task SaveChangesAsync();

    }
}
