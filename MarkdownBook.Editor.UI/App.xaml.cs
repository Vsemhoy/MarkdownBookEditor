using System.Configuration;
using System.Data;
using System.Windows;

namespace MarkdownBook.Editor.UI
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            var mainWindow = new MainWindow();

            // Если передан путь к файлу — открыть его
            if (e.Args.Length > 0)
            {
                string filePath = e.Args[0];
                if (System.IO.File.Exists(filePath) &&
                    System.IO.Path.GetExtension(filePath).Equals(".mdbx", System.StringComparison.OrdinalIgnoreCase))
                {
                    mainWindow.OpenBook_Action(filePath);
                }
            }

            EnsureFileAssociation();
            mainWindow.Show();

        }


        private void EnsureFileAssociation()
        {
            try
            {
                string ext = ".mdbx";
                string progId = "MarkdownBook.Editor";
                string description = "Markdown Book Document";
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;

                // Проверяем, зарегистрировано ли уже
                using (var key = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(ext))
                {
                    if (key?.GetValue("") as string == progId)
                        return; // уже зарегистрировано
                }

                // Регистрируем
                using (var key = Microsoft.Win32.Registry.ClassesRoot.CreateSubKey(ext))
                {
                    key.SetValue("", progId);
                }

                using (var key = Microsoft.Win32.Registry.ClassesRoot.CreateSubKey(progId))
                {
                    key.SetValue("", description);
                    using (var shellKey = key.CreateSubKey(@"shell\open\command"))
                    {
                        shellKey.SetValue("", $"\"{exePath}\" \"%1\"");
                    }
                }

                // Обновляем иконку (опционально)
                // Shell32.SHChangeNotify(Shell32.SHCNE_ASSOCCHANGED, Shell32.SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
            }
            catch
            {
                // Игнорируем ошибки (нет прав и т.д.)
            }
        }
    }

}
