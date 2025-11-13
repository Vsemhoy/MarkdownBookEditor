using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarkdownBook.Editor.Core.Models
{
    public class AppConfig
    {
        // Название программы

        public string appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MarkdownBookEditor", "settings.json"
        );
        public string appDataRecentPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MarkdownBookEditor", "recentfiles.json"
        );
        public string ApplicationName { get; set; } = "Markdown Book Editor";

        // Расширение файла книги
        public string BookFileExtension { get; set; } = ".mdbx";

        // Стандартное имя новой книги
        public string DefaultBookNamePattern { get; set; } = "Book_{0}_{1:yyyyMMdd}_{2:D3}";

        // Имя файла метаданных
        public string MetadataFileName { get; set; } = "book.json";

        // Имя файла оглавления
        public string TableOfContentsFileName { get; set; } = "toc.md";
        public string PreviewFileName { get; set; } = "preview.html";

        // Папка с исходниками
        public string SourceDirectoryName { get; set; } = "src";

        // Системная папка для изображений
        public string ImagesDirectoryName { get; set; } = ".imagesource";

        // Расширения поддерживаемых изображений
        public string[] SupportedImageExtensions { get; set; } =
        {
            ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".svg"
        };



        // Размер миниатюр
        public int ThumbnailWidth { get; set; } = 150;
        public int ThumbnailHeight { get; set; } = 150;

        // Путь к директории приложения для временных файлов
        public string TempDirectory { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MarkdownBookEditor", "Temp");

        //public string SetTempDirectory(string id)
        //{
        //    TempDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MarkdownBookEditor", "Temp");
        //    return TempDirectory;
        //}

        // Метод генерации имени книги
        public string GenerateNewBookName(string title)
        {
            var datePart = DateTime.Now.ToString("yyyyMMdd");
            var counter = 1; // В реальном случае нужно проверять существующие файлы

            return string.Format(DefaultBookNamePattern,
                               title.Replace(" ", "_"),
                               DateTime.Now,
                               counter);
        }

        // Метод генерации имени главы
        public string GenerateChapterFileName(string chapterTitle)
        {
            var safeTitle = chapterTitle
                .Replace(" ", "_")
                .Replace("/", "_")
                .Replace("\\", "_")
                .Replace(":", "_")
                .Replace("*", "_")
                .Replace("?", "_")
                .Replace("\"", "_")
                .Replace("<", "_")
                .Replace(">", "_")
                .Replace("|", "_");

            return $"{safeTitle}.md";
        }
    }
}
