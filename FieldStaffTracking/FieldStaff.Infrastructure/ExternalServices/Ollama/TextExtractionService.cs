using DocumentFormat.OpenXml.Packaging;
using FieldStaff.Application.Features.KnowledgeBase.Interfaces;
using UglyToad.PdfPig;


namespace FieldStaff.Infrastructure.ExternalServices.Ollama
{
    public class TextExtractionService : ITextExtractionService
    { 
        public async Task<string> ExtractTextAsync(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Document not found", filePath);

            string extension = Path.GetExtension(filePath).ToLowerInvariant();

            return extension switch
            {
                ".pdf" => ExtractPdfText(filePath),
                ".docx" => ExtractDocxText(filePath),
                ".txt" => await File.ReadAllTextAsync(filePath),
                _ => throw new NotSupportedException(
                    $"The file type '{extension}' is not supported")
            };
        }

        private string ExtractPdfText(string filePath)
        {
            using var document = PdfDocument.Open(filePath);

            return string.Join(
                Environment.NewLine,
                document.GetPages()
                .Select(page => page.Text));
        }

        private string ExtractDocxText(string filePath)
        {
            using var document = WordprocessingDocument.Open(filePath, false);

            return document.MainDocumentPart?.Document.Body?.InnerText
                ?? string.Empty;
        }
    }
}
