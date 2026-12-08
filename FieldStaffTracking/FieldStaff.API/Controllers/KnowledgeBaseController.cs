
using System.Security.Claims;
using FieldStaff.Application.Features.KnowledgeBase.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldStaff.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class KnowledgeBaseController : ControllerBase
    {
        private readonly IKnowledgeBaseService _knowledgeBaseService;

        public KnowledgeBaseController(
            IKnowledgeBaseService knowledgeBaseService)
        {
            _knowledgeBaseService = knowledgeBaseService;
        }

        // POST: api/KnowledgeBase/upload-document
        [HttpPost("upload-document")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadDocument(
            IFormFile?file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new
                {
                    message = "Please select a valid document to upload."
                });
            }

            // Get the authenticated user's ID from JWT claims
            var userIdClaim =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("UserId")?.Value
                ?? User.FindFirst("userId")?.Value;

            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new
                {
                    message = "Invalid authentication token."
                });
            }

            await using var stream = file.OpenReadStream();

            int documentId =
                await _knowledgeBaseService.UploadDocumentAsync(
                    stream,
                    file.FileName,
                    file.Length,
                    userId
                );

            return Ok(new
            {
                success = true,
                message = "Document uploaded and processed successfully.",
                documentId
            });
        }

        // GET: api/KnowledgeBase/get-all-documents
        [HttpGet("get-all-documents")]
        public async Task<IActionResult> GetAllDocuments()
        {
            var documents =
                await _knowledgeBaseService.GetAllDocumentsAsync();

            return Ok(documents);
        }

        // GET: api/KnowledgeBase/get-document-by-id/{documentId}
        [HttpGet("get-document-by-id/{documentId:int}")]
        public async Task<IActionResult> GetDocumentById(int documentId)
        {
            if (documentId <= 0)
            {
                return BadRequest(new
                {
                    message = "Invalid document ID."
                });
            }

            var document =
                await _knowledgeBaseService.GetDocumentByIdAsync(documentId);

            if (document == null)
            {
                return NotFound(new
                {
                    message = "Document not found."
                });
            }

            return Ok(document);
        }

        [HttpGet("search-relevant-chunks")]
        public async Task<IActionResult> SearchRelevantChunks([FromQuery] string query, [FromQuery] int limit)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return BadRequest(new
                {
                    message = "Search query is required."
                });
            }

            if (limit <= 0)
            {
                return BadRequest(new
                {
                    message = "Limit must be greater than zero."
                });
            }

            var results = await _knowledgeBaseService.SearchRelevantChunksAsync(query, limit);

            return Ok(new
            {
                success = true,
                query,
                totalResults = results.Count,
                results
            });


        }
    }
}
