using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarkdownBook.Editor.Core.Models
{
    public class RecentFileInfo
    {
        public string FilePath { get; set; }
        public string FileName { get; set; }
        public DateTime LastOpened { get; set; }

        public static List<RecentFileInfo> GetRecentFiles(string filePath)
        {
            string json = "";
            if (File.Exists(filePath))
            {
                json = File.ReadAllText(filePath);
            }
            ;

            if (json.Length > 0) // Исправлено: было "json.Length" вместо "json.Length"
            {
                return JsonConvert.DeserializeObject<List<RecentFileInfo>>(json);
            }
            else
            {
                return new List<RecentFileInfo>();
            }
        }

        public static void SetRecentFiles(List<RecentFileInfo> data, string filePath)
        {
            string json = JsonConvert.SerializeObject(data, Formatting.Indented);
            File.WriteAllText(filePath, json);
        }
    }
}