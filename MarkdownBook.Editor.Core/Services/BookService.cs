using MarkdownBook.Editor.Core.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;



namespace MarkdownBook.Editor.Core.Services
{
    public class BookService
    {
        public string BookSourcePath { get; private set; }
        public string TempDirectory { get; private set; }
        public BookMetadata metadata { get; private set; }

        public string activeDocument { get; set; } = "";
        public string activeDirectory { get; set; } = "";

        public string SourceDirectory { get; private set; }
        public List<FileSystemInfo> DocumentFiles { get; private set; } = new List<FileSystemInfo>();


        private readonly AppConfig _config;

        public string Domain { get; set; } = "test.localhost";

        public BookService(AppConfig config)
        {
            _config = config;
        }






        public void SetActiveDocument(string documentPath)
        {
            this.activeDocument = documentPath;
            if (metadata != null)
            {
                metadata.OpenedDocument = documentPath;
                SaveMetadata();
            }
        }

        public void SetActiveDirectory(string directoryPath)
        {
            this.activeDirectory = directoryPath;
            if (metadata != null)
            {
                //metadata.OpenedDirectories.Add(directoryPath);
                metadata.OpenedDirectory = directoryPath;
                SaveMetadata();
            }
        }






        public void CreateNewBook(string bookTitle, string destinationPath)
        {
            // Генерируем уникальный ID для книги
            Guid bookId = Guid.NewGuid();

            // Создаем структуру директорий и файлов
            string tempDir = Path.Combine(_config.TempDirectory, bookId.ToString());
            Directory.CreateDirectory(tempDir);

            string srcDir = Path.Combine(tempDir, _config.SourceDirectoryName);
            Directory.CreateDirectory(srcDir);
            string imgDir = Path.Combine(tempDir, _config.ImagesDirectoryName);
            Directory.CreateDirectory(imgDir);

            this.TempDirectory = tempDir;

            // Создаем файл метаданных book.json
            var metadata = new BookMetadata
            {
                Id = bookId.ToString(),
                Title = bookTitle,
                Author = GetCurrentUserName(),
                Cover = string.Empty,
                Description = string.Empty,
                CoverImage = string.Empty,

            };
            //Domain = bookId.ToString().Replace("-", "").Replace(" ", "") + ".localhost";
            metadata.LastOpener = GetCurrentUserName();
            metadata.LastOpened = DateTime.Now;
            this.metadata = metadata;
            string metadataFilePath = Path.Combine(tempDir, _config.MetadataFileName);
            File.WriteAllText(metadataFilePath, JsonConvert.SerializeObject(metadata, Formatting.Indented));

            // Создаем файл оглавления toc.md
            string tocFilePath = Path.Combine(tempDir, _config.TableOfContentsFileName);
            File.WriteAllText(tocFilePath, "# Table of Contents\n\n");

            // Создаем главную страницу index.md
            string indexFilePath = Path.Combine(srcDir, "index.md");
            File.WriteAllText(indexFilePath, $"# {bookTitle}\n\nWelcome to your new book!");

            // Создаем архив .mdbx
            string zipPath = destinationPath;
            this.BookSourcePath = zipPath;
            if (File.Exists(zipPath))
                File.Delete(zipPath);

            ZipFile.CreateFromDirectory(tempDir, zipPath);

            // Удаляем временные файлы
            //Directory.Delete(tempDir, true);

            OpenBook(zipPath);
        }


        public BookMetadata OpenBook(string filePath)
        {
            string tempDir = Path.Combine(_config.TempDirectory, Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            this.BookSourcePath = filePath;
            // Распаковываем архив в временную папку
            ZipFile.ExtractToDirectory(filePath, tempDir);

            // Читаем метаданные из book.json
            string metadataFilePath = Path.Combine(tempDir, _config.MetadataFileName);
            if (!File.Exists(metadataFilePath))
                throw new FileNotFoundException("Метаданные книги не найдены.");

            var metadata = JsonConvert.DeserializeObject<BookMetadata>(File.ReadAllText(metadataFilePath));
            var itemId = metadata.Id;


            string bookDirectory = Path.Combine(_config.TempDirectory, metadata.Id);

            // Если папка с таким ID уже существует, удаляем её
            if (Directory.Exists(bookDirectory))
            {
                Directory.Delete(bookDirectory, true);
            }

            // Перемещаем распакованный архив в папку с ID книги
            Directory.Move(tempDir, bookDirectory);

            // Обновляем метаданные с учетом текущего пользователя системы
            ////metadata.Author = GetCurrentUserName();
            //metadata.LastEditor = GetCurrentUserName();
            metadata.LastOpener = GetCurrentUserName();
            metadata.LastOpened = DateTime.Now;
            //Domain = metadata.Id.Replace("-", "").Replace(" ", "") + ".localhost";
            //metadata.LastModified = DateTime.Now;
            metadataFilePath = Path.Combine(bookDirectory, _config.MetadataFileName);
            // Сохраняем обновленные метаданные обратно в файл
            File.WriteAllText(metadataFilePath, JsonConvert.SerializeObject(metadata, Formatting.Indented));

            this.metadata = metadata;
            this.activeDocument = metadata.OpenedDocument;
            this.activeDirectory = metadata.OpenedDirectory;
            // Определяем директорию исходников
            this.TempDirectory = bookDirectory;
            SourceDirectory = Path.Combine(bookDirectory, _config.SourceDirectoryName);
            string imgDir = Path.Combine(bookDirectory, _config.ImagesDirectoryName);
            if (!Directory.Exists(imgDir))
            {
                Directory.CreateDirectory(imgDir);
            };

            // Сканируем файлы документа
            ScanDocumentFiles();

            return metadata;
        }

        private string GetCurrentUserName()
        {
            using (var identity = WindowsIdentity.GetCurrent())
            {
                return identity.Name;
            }
        }



        public void ScanDocumentFiles()
        {
            DocumentFiles.Clear();

            if (Directory.Exists(SourceDirectory))
            {
                try
                {
                    // Добавляем все директории (без скрытых)
                    var directories = Directory.GetDirectories(SourceDirectory, "*", SearchOption.AllDirectories)
                                              .Where(dir => !Path.GetFileName(dir).StartsWith("."));

                    foreach (var dir in directories)
                    {
                        DocumentFiles.Add(new DirectoryInfo(dir));
                    }

                    // Добавляем файлы
                    var files = Directory.GetFiles(SourceDirectory, "*.md", SearchOption.AllDirectories);
                    foreach (var file in files)
                    {
                        DocumentFiles.Add(new FileInfo(file));
                    }
                }
                catch (Exception ex)
                {
                    //MessageBox.Show($"Ошибка сканирования директорий: {ex.Message}");
                }
            }
        }


        public string SaveBook()
        {
            var response = string.Empty;

            // Читаем метаданные из book.json
            string metadataFilePath = Path.Combine(TempDirectory, _config.MetadataFileName);
            if (!File.Exists(metadataFilePath))
                throw new FileNotFoundException("Метаданные книги не найдены.");

            var metadata = JsonConvert.DeserializeObject<BookMetadata>(File.ReadAllText(metadataFilePath));
            metadata.LastEditor = GetCurrentUserName();
            metadata.LastModified = DateTime.Now;

            metadataFilePath = Path.Combine(TempDirectory, _config.MetadataFileName);
            // Сохраняем обновленные метаданные обратно в файл
            File.WriteAllText(metadataFilePath, JsonConvert.SerializeObject(metadata, Formatting.Indented));

            if (File.Exists(BookSourcePath))
                File.Delete(BookSourcePath);

            ZipFile.CreateFromDirectory(this.TempDirectory, BookSourcePath);

            return response;
        }


        public void CloseBook()
        {
            // Удаляем временную папку
            if (Directory.Exists(TempDirectory))
            {
                try
                {
                    Directory.Delete(TempDirectory, true);
                }
                catch
                {
                    // Игнорируем ошибки при удалении временных файлов
                }
            }
        }












        public string LoadContent()
        {

            if (activeDocument != string.Empty)
            {
                return File.ReadAllText(activeDocument);
            }
            return "";
        }

        public void SaveContent(string content)
        {
            if (activeDocument != string.Empty && activeDocument != null)
            {
                File.WriteAllText(activeDocument, content);
            }
        }




        // Метод для добавления директории в список открытых
        public void AddOpenedDirectory(string directoryPath)
        {
            if (!metadata.OpenedDirectories.Contains(StripDirectory(directoryPath)))
            {
                metadata.OpenedDirectories.Add(StripDirectory(directoryPath));
                SaveMetadata(); // Сохраняем изменения
            }
        }

        // Метод для удаления директории из списка открытых
        public void RemoveOpenedDirectory(string directoryPath)
        {
            if (metadata.OpenedDirectories.Contains(StripDirectory(directoryPath)))
            {
                metadata.OpenedDirectories.Remove(StripDirectory(directoryPath));
                SaveMetadata(); // Сохраняем изменения
            }
        }

        // Метод для проверки, открыта ли директория
        public bool IsDirectoryOpened(string directoryPath)
        {
            return metadata.OpenedDirectories.Contains(StripDirectory(directoryPath));
        }

        // Метод для сохранения метаданных в JSON
        private void SaveMetadata()
        {
            try
            {
                string metadataFilePath = Path.Combine(TempDirectory, _config.MetadataFileName);
                string json = JsonConvert.SerializeObject(metadata, Formatting.Indented);
                File.WriteAllText(metadataFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка сохранения метаданных: {ex.Message}");
            }
        }

        // Метод для загрузки метаданных
        public void LoadMetadata()
        {
            try
            {
                if (File.Exists("book_metadata.json"))
                {
                    string json = File.ReadAllText("book_metadata.json");
                    metadata = JsonConvert.DeserializeObject<BookMetadata>(json) ?? new BookMetadata();
                }
                else
                {
                    metadata = new BookMetadata();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки метаданных: {ex.Message}");
                metadata = new BookMetadata();
            }
        }


        public string StripDirectory(string directoryPath)
        {
            string tempDir = Path.Combine(_config.TempDirectory, metadata.Id, _config.SourceDirectoryName);
            string strpath = directoryPath.Replace(tempDir, "");
            if (strpath.StartsWith('/'))
            {
                strpath = strpath.TrimStart('/');
            }
            if (strpath.StartsWith('\\'))
            {
                strpath = strpath.TrimStart('\\');
            }
            return strpath;
        }

        public string UnStripDirectory(string directoryPath)
        {
            return Path.Combine(_config.TempDirectory, metadata.Id, _config.SourceDirectoryName, directoryPath);
        }
        public string GetSourceDirectory()
        {
            if (metadata != null)
            {
                return Path.Combine(_config.TempDirectory, metadata.Id, _config.SourceDirectoryName);
            }
            return null;
        }
        public string GetRootDirectory()
        {
            if (metadata != null)
            {
                return Path.Combine(_config.TempDirectory, metadata.Id);
            }
            return null;
        }

        public string GetImageDirectory()
        {
            string imgDir = Path.Combine(_config.TempDirectory, metadata.Id, _config.ImagesDirectoryName);
            return imgDir;
        }
        public string GetPreviewFileName()
        {
            return _config.PreviewFileName;
        }
    }
}
