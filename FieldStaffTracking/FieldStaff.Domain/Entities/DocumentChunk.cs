


namespace FieldStaff.Domain.Entities
{
    public class DocumentChunk : BaseEntity
    {
    
        public int ChunkId { get; set; }
        public int DocumentId { get; set; }
        public int ChunkIndex { get; set; }
        public string ChunkText { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; } = false;
        public int? PageNumber { get; set; }
        // Navigation property
        public KnowledgeDocument? Document { get; set; }
    }
}

