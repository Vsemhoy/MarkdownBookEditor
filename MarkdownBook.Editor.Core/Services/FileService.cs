using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarkdownBook.Editor.Core.Services
{
    public class FileService
    {
        public static async Task<string> ReadFileAsync(string filePath)
        {
            if (!File.Exists(filePath))
                return string.Empty;

            return await File.ReadAllTextAsync(filePath);
        }

        public static async Task<bool> WriteFileAsync(string filePath, string content)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                await File.WriteAllTextAsync(filePath, content);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
