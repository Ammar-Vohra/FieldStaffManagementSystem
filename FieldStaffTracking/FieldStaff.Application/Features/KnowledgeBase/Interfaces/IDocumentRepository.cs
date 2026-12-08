using FieldStaff.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FieldStaff.Application.Features.KnowledgeBase.Interfaces
{
    public interface IDocumentRepository
    {
        Task<KnowledgeDocument?> GetByIdAsync(int documentId);
        Task<List<KnowledgeDocument>> GetAllAsync();
        Task CreateChunksAsync(List<DocumentChunk> chunks);
        Task<KnowledgeDocument> CreateAsync(KnowledgeDocument document);
        Task UpdateAsync(KnowledgeDocument document);
        Task SaveChangesAsync();
    }
}
