using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FieldStaff.Application.Features.KnowledgeBase.DTOs
{
    public class RetrievedChunkDto
    {
        public int ChunkId { get; set; }

        public int DocumentId { get; set; }

        public string DocumentName { get; set; } = string.Empty;

        public string ChunkText { get; set; } = string.Empty;

        public int ChunkIndex { get; set; }

        public int? PageNumber { get; set; }

        public float Score { get; set; }
    }
}
