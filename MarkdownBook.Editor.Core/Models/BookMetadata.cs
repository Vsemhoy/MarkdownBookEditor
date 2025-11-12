using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarkdownBook.Editor.Core.Models
{
    public class BookMetadata
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public string LastEditor { get; set; }
        public string LastOpener { get; set; }
        public string Description { get; set; }
        public string OpenedDocument { get; set; }
        public string OpenedDirectory { get; set; }
        public string Cover { get; set; }
        public string CoverImage { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime LastModified { get; set; } = DateTime.Now;
        public DateTime LastOpened { get; internal set; }
        public string Version { get; set; } = "1.0.0";
        public List<ChapterInfo> Chapters { get; set; } = new List<ChapterInfo>();

        public List<string> OpenedDirectories { get; set; } = new List<string>();
    }
}
