using MarkdownBook.Editor.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarkdownBook.Editor.Core.Interfaces
{
    public interface IBookRepository
    {
        Task<bool> CreateNewBookAsync(string bookPath, string title, string author);
        Task<BookMetadata> LoadBookAsync(string bookPath);
        Task SaveBookAsync(BookMetadata metadata);

        // Новые методы для работы с главами
        Task<string> AddChapterAsync(string chapterTitle, string content = "");
        Task<string> GetChapterContentAsync(string chapterPath);
        Task<bool> UpdateChapterAsync(string chapterPath, string newContent);
        Task<bool> DeleteChapterAsync(string chapterPath);

        // Методы для работы с файловой системой
        Task<string> GetBookDirectoryPath();
        Task<string> GetImagesFolderPathForChapter(string chapterPath);

        Task<List<ChapterInfo>> GetBookStructureAsync();
    }
}
