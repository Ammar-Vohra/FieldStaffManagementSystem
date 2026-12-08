using FieldStaff.Application.Features.KnowledgeBase.DTOs;
using FieldStaff.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FieldStaff.Application.Features.KnowledgeBase.Interfaces
{
    public interface IKnowledgeBaseService
    {
        Task<int> UploadDocumentAsync(Stream fileStream, string fileName, long fileSize, int uploadedBy);

        Task<List<KnowledgeDocument>> GetAllDocumentsAsync();
        Task<KnowledgeDocument?> GetDocumentByIdAsync(int documentId);
        Task<List<RetrievedChunkDto>> SearchRelevantChunksAsync(string query, int limit);
    }
}
