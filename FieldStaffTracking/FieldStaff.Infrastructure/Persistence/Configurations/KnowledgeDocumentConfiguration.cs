
using FieldStaff.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FieldStaff.Infrastructure.Persistence.Configurations
{
    public class KnowledgeDocumentConfiguration : IEntityTypeConfiguration<KnowledgeDocument>
    {
        public void Configure(EntityTypeBuilder<KnowledgeDocument> builder)
        {
            builder.ToTable("KnowledgeDocuments");

            builder.HasKey(d => d.DocumentId);

            builder.Property(d => d.FileName)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(d => d.FileType)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(d => d.FilePath)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(d => d.FileSize)
                .IsRequired();

            builder.Property(d => d.UploadedBy)
                .IsRequired();

            builder.Property(d => d.UploadedAt)
                .IsRequired();

            // Document uploader relationship
            builder.HasOne(d => d.Uploader)
                .WithMany()
                .HasForeignKey(d => d.UploadedBy)
                .OnDelete(DeleteBehavior.Restrict);

            // Document chunks relationship
            builder.HasMany(d => d.Chunks)
                .WithOne(c => c.Document)
                .HasForeignKey(c => c.DocumentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
