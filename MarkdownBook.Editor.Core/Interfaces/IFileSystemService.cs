using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarkdownBook.Editor.Core.Interfaces
{
    public interface IFileSystemService
    {
        Task<string> CreateWorkingDirectoryAsync(string bookName);
        Task<bool> DeleteDirectoryAsync(string directoryPath);
        Task<string> GetImagesFolderForChapterAsync(string chapterPath);
        Task<bool> EnsureDirectoriesExistAsync(string basePath, string[] directories);
    }
}
