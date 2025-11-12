using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarkdownBook.Editor.Core.Models
{
    public class ChapterInfo
    {
        public string Path { get; set; }
        public string Title { get; set; }
        public string ContentPreview { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime LastModified { get; set; } = DateTime.Now;
        public List<string> ImageReferences { get; set; } = new List<string>();
    }
}
