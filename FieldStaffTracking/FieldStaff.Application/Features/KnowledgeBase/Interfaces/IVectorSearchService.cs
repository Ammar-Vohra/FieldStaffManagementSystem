using FieldStaff.Domain.Entities;
using FieldStaff.Application.Features.KnowledgeBase.DTOs;

namespace FieldStaff.Application.Features.KnowledgeBase.Interfaces
{
    public interface IVectorSearchService
    {
        Task StoreChunksAsync(List<DocumentChunk> chunks, List<float[]> embeddings);
        Task<List<RetrievedChunkDto>> SearchAsync(float[] queryEmbedding, int limit = 5);
        Task DeleteDocumentVectorsAsync(int documentId);

    }
}
