using System.Net.Http.Json;
using FieldStaff.Application.Features.KnowledgeBase.Interfaces;
using FieldStaff.Infrastructure.ExternalServices.Ollama.Models;


namespace FieldStaff.Infrastructure.ExternalServices.Ollama
{
    public class EmbeddingService : IEmbeddingService
    {
        private readonly HttpClient _httpClient;

        public EmbeddingService(HttpClient httpClient)      
        {
            _httpClient = httpClient;
        }

        public async Task<List<float[]>> GenerateDocumentEmbeddingsAsync(List<string> texts)
        {
            if (texts == null || texts.Count == 0)
                return new List<float[]>();

            var request = new EmbeddingRequest
            {
                Model = "nomic-embed-text",
                Input = texts.Select(text =>
                    $"search_document: {text}").ToList()
            };

            var response = await _httpClient.PostAsJsonAsync(
                "/api/embed", request);

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<EmbeddingResponse>();

            return result?.Embeddings ?? new List<float[]>();

        }

        public async Task<float[]> GenerateQueryEmbeddingsAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException(
                    "Query text cannot be empty.", nameof(text));

            var request = new EmbeddingRequest
            {
                Model = "nomic-embed-text",
                Input = new List<string>
                {
                    $"search_query: {text}"
                }
            };

            var response = await _httpClient.PostAsJsonAsync(
                "/api/embed", request);

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<EmbeddingResponse>();

            return result?.Embeddings.FirstOrDefault()
                ?? throw new InvalidOperationException(
                    "Ollama returned no embedding.");
        }
    }
}
