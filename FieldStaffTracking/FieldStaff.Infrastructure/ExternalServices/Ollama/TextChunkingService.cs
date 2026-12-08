using FieldStaff.Application.Features.KnowledgeBase.Interfaces;

namespace FieldStaff.Infrastructure.ExternalServices.Ollama
{
    public class TextChunkingService : ITextChunkingService
    {
        private const int ChunkSize = 1000;
        private const int Overlap = 150;

        public List<string> SplitIntoChunks(string text)
        {
            var chunks = new List<string>();

            if (string.IsNullOrWhiteSpace(text))
                return chunks;

            text = text.Trim();

            int start = 0;

            while (start < text.Length)
            {
                int length = Math.Min(ChunkSize, text.Length - start);
                string chunk = text.Substring(start, length).Trim();

                if (!string.IsNullOrWhiteSpace(chunk))
                    chunks.Add(chunk);

                start += ChunkSize - Overlap;
            }

            return chunks; 
        }
    }
}
