using FieldStaff.Application.Features.KnowledgeBase.Interfaces;
using FieldStaff.Application.Features.KnowledgeBase.DTOs;
using FieldStaff.Domain.Entities;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using static Qdrant.Client.Grpc.Conditions;


namespace FieldStaff.Infrastructure.ExternalServices.Ollama
{
    public class QdrantVectorSearchService : IVectorSearchService
    {
        private readonly QdrantClient _client;

        private const string CollectionName = "field_staff_knowledge";
        private const int VectorSize = 768;

        public QdrantVectorSearchService(QdrantClient client)
        {
            _client = client;
        }

        private async Task EnsureCollectionExistsAsync()
        {
            bool exists = await _client.CollectionExistsAsync(CollectionName);

            if (!exists)
            {
                await _client.CreateCollectionAsync(
                    CollectionName,
                    new VectorParams
                    {
                        Size = (ulong)VectorSize,
                        Distance = Distance.Cosine
                    });
            }
        }

        public async Task StoreChunksAsync(List<DocumentChunk> chunks, List<float[]> embeddings)
        {
            if (chunks == null || embeddings == null)
                throw new ArgumentNullException();

            if (chunks.Count != embeddings.Count)
                throw new ArgumentException("Chunks and embeddings count must match.");

            if (chunks.Count == 0)
                return;

            await EnsureCollectionExistsAsync();

            var points = new List<PointStruct>();

            for (int i = 0; i < chunks.Count; i++) 
            {
                var chunk = chunks[i];
                var embedding = embeddings[i];

                if (embedding.Length != VectorSize)
                    throw new ArgumentException("Embedding dimension must be 768.");

                var point = new PointStruct
                {
                    Id = (ulong)chunk.ChunkId,
                    Vectors = embedding,
                    Payload =
                    {
                        ["ChunkId"] = chunk.ChunkId,
                        ["DocumentId"] = chunk.DocumentId,
                        ["DocumentName"] = chunk.Document?.FileName ?? string.Empty,
                        ["ChunkText"] = chunk.ChunkText,
                        ["ChunkIndex"] = chunk.ChunkIndex
                    }
                };


                if (chunk.PageNumber.HasValue)
                {
                    point.Payload["PageNumber"] = chunk.PageNumber.Value;
                }

                points.Add(point);
            }

            await _client.UpsertAsync(CollectionName, points);
        }


        public async Task<List<RetrievedChunkDto>> SearchAsync(float[] queryEmbeddng, int limit = 5)
        {
            if (queryEmbeddng == null || queryEmbeddng.Length != VectorSize)
                throw new ArgumentException("Query Embedding must contain 768 dimensions.");

            if (limit <= 0)
                throw new ArgumentException("Search limit must be greater than zero.");

            await EnsureCollectionExistsAsync();

            var results = await _client.SearchAsync(
                collectionName: CollectionName,
                vector: queryEmbeddng,
                limit: (ulong)limit,
                payloadSelector: true);

            return results.Select(point =>
            {
                var payload = point.Payload;

                return new RetrievedChunkDto
                {
                    ChunkId = GetIntValue(payload, "ChunkId"),
                    DocumentId = GetIntValue(payload, "DocumentId"),
                    DocumentName = GetStringValue(payload, "DocumentName"),
                    ChunkText = GetStringValue(payload, "ChunkText"),
                    ChunkIndex = GetIntValue(payload, "ChunkIndex"),
                    PageNumber = GetNullableIntValue(payload, "PageNumber"),
                    Score = point.Score
                };
            }).ToList();
        }

        public async Task DeleteDocumentVectorsAsync(int documentId)
        {
            await EnsureCollectionExistsAsync();

            await _client.DeleteAsync(
                CollectionName,
                filter: Match("DocumentId", documentId));
        }

        private static int GetIntValue(
            Google.Protobuf.Collections.MapField<string, Value> payload,
            string key)
        {
            return payload.TryGetValue(key, out var value)
                ? (int)value.IntegerValue
                : 0;
        }

        private static int? GetNullableIntValue(
            Google.Protobuf.Collections.MapField<string, Value> payload,
            string key)
        {
            return payload.TryGetValue(key, out var value)
                ? (int)value.IntegerValue
                : null;
        }

        private static string GetStringValue(
            Google.Protobuf.Collections.MapField<string, Value> payload,
            string key)
        {
            return payload.TryGetValue(key, out var value)
                ? value.StringValue
                : string.Empty;
        }

    }
}
