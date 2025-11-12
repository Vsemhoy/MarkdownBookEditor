using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarkdownBook.Editor.Core.Interfaces
{
    public interface IImageService
    {
        Task<string> AddImageToChapterAsync(string imagePath, string chapterPath);
        Task<bool> RemoveImageReferenceAsync(string imagePath, bool removeFile = false);
        Task<string> GenerateThumbnailPathAsync(string originalImagePath);
        Task<List<string>> GetAvailableImagesInFolderAsync(string folderPath);
    }
}
