using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FieldStaff.Application.Features.KnowledgeBase.Interfaces
{
    public interface ITextChunkingService
    {
        List<string> SplitIntoChunks(string text);
    }
}
