
using FieldStaff.Application.Features.Chat.Interfaces;
using FieldStaff.Domain.Entities;
using FieldStaff.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FieldStaff.Infrastructure.Repositories
{
    public class ChatRepository : IChatRepository
    {
        private readonly FieldStaffDbContext _context;

        public ChatRepository(FieldStaffDbContext context)
        {
            _context = context;
        }

        // Conversations
        public async Task<ChatConversation> CreateConversationAsync(ChatConversation conversation)
        {
            await _context.ChatConversations.AddAsync(conversation);
            return conversation;
        }

        public async Task<ChatConversation?> GetConversationByIdAsync(int conversationId, int userId)
        {
            return await _context.ChatConversations
                .FirstOrDefaultAsync(c =>
                    c.ConversationId == conversationId &&
                    c.UserId == userId);
        }

        public async Task<List<ChatConversation>> GetUserConversationsAsync(int userId)
        {
            return await _context.ChatConversations
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
        }

        // Messages
        public async Task<List<ChatMessage>> GetConversationMessagesAsync(int conversationId, int userId)
        {
            return await _context.ChatMessages
                .AsNoTracking()
                .Where(m =>
                    m.ConversationId == conversationId &&
                    m.Conversation.UserId == userId)
                .OrderBy(m => m.CreatedAt)
                .ThenBy(m => m.MessageId)
                .ToListAsync();
        }

        public async Task<ChatMessage> CreateMessageAsync(ChatMessage message)
        {
            await _context.ChatMessages.AddAsync(message);
            return message;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
