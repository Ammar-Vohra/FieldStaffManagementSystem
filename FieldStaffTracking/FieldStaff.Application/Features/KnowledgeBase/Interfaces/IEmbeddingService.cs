using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FieldStaff.Application.Features.KnowledgeBase.Interfaces
{
    public interface IEmbeddingService
    {
        Task<List<float[]>> GenerateDocumentEmbeddingsAsync(List<string> texts);
        Task<float[]> GenerateQueryEmbeddingsAsync(string text);
    }
}
