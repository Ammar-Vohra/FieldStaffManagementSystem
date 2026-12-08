using FieldStaff.Application.Features.KnowledgeBase.DTOs;
using FieldStaff.Application.Features.KnowledgeBase.Interfaces;
using FieldStaff.Domain.Entities;
using Microsoft.Extensions.Hosting;

namespace FieldStaff.Infrastructure.ExternalServices.Ollama 
{
    public class KnowledgeBaseService : IKnowledgeBaseService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly ITextExtractionService _textExtractionService;
        private readonly ITextChunkingService _textChunkingService;
        private readonly IEmbeddingService _embeddingService;
        private readonly IVectorSearchService _vectorSearchService;
        private readonly IHostEnvironment _environment;

        public KnowledgeBaseService(IDocumentRepository documentRepository, ITextExtractionService textExtractionService, ITextChunkingService textChunkingService, IEmbeddingService embeddingService, IVectorSearchService vectorSearchService, IHostEnvironment environment)     
        {
            _documentRepository = documentRepository;
            _textExtractionService = textExtractionService;
            _textChunkingService = textChunkingService;
            _embeddingService = embeddingService;
            _vectorSearchService = vectorSearchService;
            _environment = environment;
        }

        public async Task<int> UploadDocumentAsync(Stream fileStream, string fileName, long fileSize, int uploadedBy)
        {
            if (fileStream == null || !fileStream.CanRead)
                throw new ArgumentException("Invalid file stream.");

            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException("File name is required");

            string safeFileName = Path.GetFileName(fileName);
            string extension = Path.GetExtension(safeFileName).ToLowerInvariant();

            string[] allowedExtensions = { ".pdf", ".docx", ".txt" };

            if (!allowedExtensions.Contains(extension))
                throw new ArgumentException("Only PDF, DOCX and TXT files are supported");

            string uploadFolder = Path.Combine(_environment.ContentRootPath,
                "Uploads", "KnowledgeBase");

            Directory.CreateDirectory(uploadFolder);

            string storedFileName = $"{Guid.NewGuid()}{extension}";

            string filePath = Path.Combine(uploadFolder, storedFileName);

            using (var file = new FileStream(
                filePath, 
                FileMode.Create,
                FileAccess.Write))
            {
                await fileStream.CopyToAsync(file);
            }

            var document = new KnowledgeDocument
            {
                FileName = safeFileName,
                FileType = extension,
                FileSize = fileSize,
                FilePath = filePath,
                UploadedBy = uploadedBy,
                UploadedAt = DateTime.UtcNow,
                IsActive = true,
                IsDeleted = false,
                CreatedBy = uploadedBy,
                CreatedAt = DateTime.UtcNow
            };

            await _documentRepository.CreateAsync(document);
            await _documentRepository.SaveChangesAsync();

            string extractedText = await _textExtractionService.ExtractTextAsync(filePath);

            if (string.IsNullOrWhiteSpace(extractedText))
                throw new InvalidOperationException(
                    "No text could be extracted from this document.");

            List<string> chunkTexts = _textChunkingService.SplitIntoChunks(extractedText);

            if (chunkTexts.Count == 0)
                throw new InvalidOperationException(
                    "No chunks were generated from the document.");

            List<float[]> embeddings = await _embeddingService.GenerateDocumentEmbeddingsAsync(chunkTexts);

            if (embeddings.Count != chunkTexts.Count)
                throw new InvalidOperationException(
                    "Embedding count does not match chunk count.");


            var chunks = chunkTexts.Select((text, index) =>
                new DocumentChunk
                {
                    DocumentId = document.DocumentId,
                    ChunkIndex = index,
                    ChunkText = text,
                    IsActive = true,
                    IsDeleted = false,
                    CreatedBy = uploadedBy,
                    CreatedAt = DateTime.UtcNow,
                    Document = document
                }).ToList();

            await _documentRepository.CreateChunksAsync(chunks);
            await _documentRepository.SaveChangesAsync();

            await _vectorSearchService.StoreChunksAsync(chunks, embeddings);

            return document.DocumentId;
        }

        public async Task<List<KnowledgeDocument>> GetAllDocumentsAsync()
        {
            return await _documentRepository.GetAllAsync();
        }

        public async Task<KnowledgeDocument?> GetDocumentByIdAsync(
            int documentId)
        {
            return await _documentRepository.GetByIdAsync(documentId);
        }

        public async Task<List<RetrievedChunkDto>> SearchRelevantChunksAsync(string query, int limit)
        {
            if (string.IsNullOrWhiteSpace(query))
                throw new ArgumentException("Search query cannot be empty.");

            if (limit < 0)
                throw new ArgumentException("Limit can not be less than zero.");

            var queryEmbedding = await _embeddingService.GenerateQueryEmbeddingsAsync(query);

            var retrievedChunks = await _vectorSearchService.SearchAsync(queryEmbedding, limit);

            return retrievedChunks;
        }
    }
}
