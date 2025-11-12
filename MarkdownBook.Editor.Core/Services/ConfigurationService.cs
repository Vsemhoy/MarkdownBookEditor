using MarkdownBook.Editor.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarkdownBook.Editor.Core.Services
{
    public class ConfigurationService
    {
        private static AppConfig _config;
        private static readonly object _lock = new object();

        public static AppConfig GetConfig()
        {
            if (_config == null)
            {
                lock (_lock)
                {
                    if (_config == null)
                    {
                        _config = LoadConfiguration();
                    }
                }
            }
            return _config;
        }

        private static AppConfig LoadConfiguration()
        {
            try
            {
                // Можно загружать из файла конфигурации, если есть
                var config = new AppConfig();

                // Создаем директорию для временных файлов
                Directory.CreateDirectory(config.TempDirectory);

                return config;
            }
            catch
            {
                // В случае ошибки возвращаем дефолтную конфигурацию
                return new AppConfig();
            }
        }
    }
}
