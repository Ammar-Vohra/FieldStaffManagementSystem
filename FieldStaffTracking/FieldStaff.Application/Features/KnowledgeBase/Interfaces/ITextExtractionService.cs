using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FieldStaff.Application.Features.KnowledgeBase.Interfaces
{
    public interface ITextExtractionService
    {
        Task<string> ExtractTextAsync(string filePath);
    }
}


