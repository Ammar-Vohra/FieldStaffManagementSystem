using FieldStaff.Application.Features.KnowledgeBase.Interfaces;
using FieldStaff.Domain.Entities;
using FieldStaff.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FieldStaff.Infrastructure.Repositories
{
    public class KnowledgeBaseRepository : IDocumentRepository
    {
        private readonly FieldStaffDbContext _context;
        public KnowledgeBaseRepository(FieldStaffDbContext context)
        {
            _context = context;
        }

        public async Task<KnowledgeDocument?> GetByIdAsync(int documentId)
        {
            return await _context.KnowledgeDocuments
                .Include(d => d.Uploader)
                .FirstOrDefaultAsync(d => d.DocumentId == documentId && !d.IsDeleted);
        }

        public async Task<List<KnowledgeDocument>> GetAllAsync()
        {
            return await _context.KnowledgeDocuments
                .Include(d => d.Uploader)
                .Where(d => !d.IsDeleted)
                .ToListAsync();
        }

        public async Task CreateChunksAsync(List<DocumentChunk> chunks)
        {
            if (chunks == null || chunks.Count == 0)
                return;

            await _context.DocumentChunks.AddRangeAsync(chunks);
        }

        public async Task<KnowledgeDocument> CreateAsync(KnowledgeDocument document)
        {
            await _context.KnowledgeDocuments.AddAsync(document);
            return document;
        }

        public Task UpdateAsync(KnowledgeDocument document)
        {
            _context.KnowledgeDocuments.Update(document);
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
