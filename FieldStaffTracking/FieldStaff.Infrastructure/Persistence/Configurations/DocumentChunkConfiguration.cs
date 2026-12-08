
using FieldStaff.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FieldStaff.Infrastructure.Persistence.Configurations
{
    public class DocumentChunkConfiguration : IEntityTypeConfiguration<DocumentChunk>
    {
        public void Configure(EntityTypeBuilder<DocumentChunk> builder)
        {
            builder.ToTable("DocumentChunks");

            builder.HasKey(c => c.ChunkId);

            builder.Property(c => c.ChunkText)
                .IsRequired();

            builder.Property(c => c.ChunkIndex)
                .IsRequired();

            builder.HasIndex(c => new { c.DocumentId, c.ChunkIndex })
                .IsUnique();
        }
    }
}
