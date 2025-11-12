using ColorCode.Compilation.Languages;
using Markdig;
using MarkdownBook.Editor.Core.Models;
using MarkdownBook.Editor.Core.Services;
using MarkdownBook.Editor.UI.Extra;
using MarkdownBook.Editor.UI.Models;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Win32;
using Newtonsoft.Json;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.SymbolStore;
using System.IO;
using System.Printing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Policy;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
//using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using static System.Net.Mime.MediaTypeNames;
using Path = System.IO.Path;

namespace MarkdownBook.Editor.UI
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        AppConfig appConfig = new AppConfig();
        BookService bookService { get; set; } = null;


        ContextMenu contextMenu = new ContextMenu();

        public bool docBrowserOpened { get; set; } = true;
        public bool toolBoxOpened { get; set; } = false;

        public double toolbarHeight { get; set; } = 30;

        public double docPanelWidth { get; set; } = 200;
        public double toolPanelWidth { get; set; } = 200;
        public double mainPanelWidth { get; set; } = 400;

        public bool editNameMode { get; set; } = false;
        public string newFileName { get; set; } = string.Empty;

        private bool _isProcessingSelection = false;

        public string content { get; set; } = string.Empty;


        private System.Threading.Timer saveTimer;
        private string currentText = "";
        private readonly object lockObject = new object();
        private const int SAVE_DELAY = 1000;

        private int lastScrollPosition = 0;

        private bool Ctrl_Pressed { get; set; } = false;
        private bool TreeItem_Hovered { get; set; } = false;
        private FileSystemInfo HoveredTreeItem { get; set; } = null;
        private FileSystemInfo DraggedItem { get; set; } = null;

        private Point? _dragStartPoint = null;
        private FileSystemInfo _dragItem = null;

        public MainWindow()
        {
            InitializeComponent();
            //StartClock();

            bookService = new BookService(appConfig);

            // В WPF с WebView2

                // Подписываемся на сообщения от JS
                webPreview.WebMessageReceived += WebMessageReceived;
            

            _ = InitializeWebViewAsync();

            TextBlock_FileName.Text = "Hello Wolf!";
            ToolbarBox.Height = toolbarHeight;
            Panel_ToolBox.Visibility = Visibility.Hidden;
            Panel_DocBrowser.Visibility = Visibility.Visible;
            this.SizeChanged += MainWindow_SizeChanged;

            BuildTreeContextMenu();

            this.KeyDown += MainWindow_KeyDown;
            this.KeyUp += MainWindow_KeyUp;

            markdownEditor.Text = content;

            markdownEditor.TextChanged += (sender, e) =>
            {
                // Блокируем доступ к переменной
                lock (lockObject)
                {
                    currentText = markdownEditor.Text;
                }

                saveTimer?.Dispose();
                saveTimer = new System.Threading.Timer(SaveToFileCallback, null, SAVE_DELAY, Timeout.Infinite);
            };

            fileNameInHeader.Visibility = Visibility.Visible;
            fileNameEditorBlock.Visibility = Visibility.Hidden;

            if (docBrowserOpened)
            {
                Panel_DocBrowser.Visibility = Visibility.Visible;
                Panel_DocBrowser.Width = 300;
                Btn_DocBrowserToggler.Background = new SolidColorBrush(Colors.Gray);
                Btn_DocBrowserIcon.Fill = new SolidColorBrush(Colors.Gainsboro);
            }
            else
            {
                Panel_DocBrowser.Visibility = Visibility.Hidden;
                Panel_DocBrowser.Width = 0;
                Btn_DocBrowserToggler.Background = new SolidColorBrush(Colors.Transparent);
                Btn_DocBrowserIcon.Fill = new SolidColorBrush(Colors.DimGray);

            }
            MainWindow_SizeChanged(null, null);
        }

        private void MainWindow_KeyUp(object sender, KeyEventArgs e)
        {
            this.Ctrl_Pressed = false;
        }

        private async Task InitializeWebViewAsync()
        {
            await webPreview.EnsureCoreWebView2Async(); // гарантирует, что CoreWebView2 создан
                                                        // теперь можно
            webPreview.NavigationCompleted += (sender, args) =>
            {
                // Подписываемся на сообщения от JS
                //webPreview.WebMessageReceived += WebMessageReceived;
            };

        }

        //private async Task UpdateWebViewImageMappingAsync()
        //{
        //    string imageFolderPath = bookService.GetImageDirectory();
        //    if (webPreview.CoreWebView2 == null)
        //        return;

        //    // Убедись, что папка существует
        //    if (!Directory.Exists(imageFolderPath))
        //        return;

        //    try
        //    {
        //        // Обновляем маппинг: теперь mdbook.local → новая папка
        //        webPreview.CoreWebView2.SetVirtualHostNameToFolderMapping(
        //            bookService.Domain,
        //            @"D:\test",
        //            CoreWebView2HostResourceAccessKind.Allow);

        //    } catch (Exception ex)
        //    {
        //        MessageBox.Show("Error: " + ex.Message);
        //    }
        //    OpenDevTools();

        //}

        private void OpenDevTools()
        {
            if (webPreview.CoreWebView2 != null)
            {
                webPreview.CoreWebView2.OpenDevToolsWindow();
            }
        }

        private void WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                var message = e.TryGetWebMessageAsString();
                var json = JsonConvert.DeserializeObject<Dictionary<string, object>>(message);

                if (json["type"].ToString() == "internal-link-clicked")
                {
                    string url = json["url"].ToString();
                    // Обрабатываем переход по внутренней ссылке
                   
                    string decodedUrl = Uri.UnescapeDataString(url);
                    //NavigateToPage(url);

                    var arl = decodedUrl.Split(bookService.metadata.Id);
                    if (arl.Length == 0) return;
                    string filePath = bookService.UnStripDirectory(arl[arl.Length - 1].TrimStart('/').Replace("/", "\\"));
                    if (!File.Exists(filePath))
                    {
                        MessageBox.Show("File not found!", "Error!");
                        return;
                    }
                    fileNameInHeader.Text = Path.GetFileName(filePath);
                    Panel_Body.Visibility = Visibility.Visible;
                    bookService.SetActiveDocument(filePath);
                    bookService.SetActiveDirectory(Path.GetDirectoryName(filePath));
                    this.content = bookService.LoadContent();
                    if (!this.content.EndsWith(ExtraData.NUNS))
                    {
                        this.content += ExtraData.NUNS;
                    }
                    markdownEditor.Text = this.content;
                }

            } catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }


        private async void LoadInitialPreview()
        {
            string fullHtml = HtmlTemplates.MainPageTemplate;
            string tempHtmlPath = Path.Combine(bookService.GetRootDirectory(), bookService.GetPreviewFileName());

            //if (webPreview != null)
            //{
            //    webPreview.Source = new Uri("http://google.com"); // или другим способом очистить
            //    File.Delete(tempHtmlPath);
            //}


            File.WriteAllText(tempHtmlPath, fullHtml);
            webPreview.Source = new Uri(tempHtmlPath);

            //webPreview.NavigateToString(fullHtml);
        }

        private void SaveToFileCallback(object state)
        {
            string textToSave;

            // Блокируем доступ к переменной
            lock (lockObject)
            {
                textToSave = currentText;
            }

            Dispatcher.Invoke(() =>
            {
                if (this.content != null)
                {
                bookService.SaveContent(this.content.TrimEnd('\n'));
                Console.WriteLine("Файл сохранен!");

                }
            });
        }




        private void BuildTreeContextMenu()
        {
            MenuItem mit1 = new MenuItem();
            mit1.Header = "Create file";
            mit1.Click += HandleCreateFileFromContext;
            this.contextMenu.Items.Add(mit1);

            MenuItem mit2 = new MenuItem();
            mit2.Header = "Create folder";
            mit2.Click += HandleCreateDirectoryFromContext;
            this.contextMenu.Items.Add(mit2);

            MenuItem mit3 = new MenuItem();
            mit3.Header = "Rename";
            mit3.Click += HandleRenameFromContext;
            this.contextMenu.Items.Add(mit3);

            MenuItem mit4 = new MenuItem();
            mit4.Header = "Delete";
            mit4.Click += HandleDeleteFromContext;
            this.contextMenu.Items.Add(mit4);

            MenuItem mit5 = new MenuItem();
            mit5.Header = "Copy internal link to file";
            mit5.Click += HandleCopyFileLink;
            this.contextMenu.Items.Add(mit5);
        }

        private void HandleCopyFileLink(object sender, RoutedEventArgs e)
        {
            try
            {
                // Получаем путь к выбранному файлу (в зависимости от вашей структуры)
                var selectedItem = HoveredTreeItem; // Ваш метод получения выбранного элемента

                if (selectedItem != null)
                {
                    string filePath = bookService.StripDirectory( selectedItem.FullName); // Предполагаем свойство FilePath

                    // Обрабатываем путь для URL
                    string urlSafePath = Uri.EscapeDataString(filePath);

                    // Или если используем относительные пути:
                    string relativePath = filePath.Replace("\\", "/"); // Заменяем обратные слэши на прямые
                    string encodedPath = Uri.EscapeDataString(relativePath);

                    // Формируем ссылку (например, для Markdown)
                    string markdownLink = $"[{GetFileName(filePath)}]({encodedPath})";

                    // Копируем в буфер обмена
                    Clipboard.SetText(markdownLink);

                    // Опционально: показать уведомление
                    //ShowNotification("Ссылка скопирована в буфер обмена");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при копиро");
             }
        }

        // Вспомогательный метод для получения имени файла
        private string GetFileName(string filePath)
        {
            return Path.GetFileName(filePath);
        }

        private void HandleCreateFileFromContext(object sender, RoutedEventArgs e)
        {
            CreateNewFile();
        }
        private void HandleCreateDirectoryFromContext(object sender, RoutedEventArgs e)
        {
            CreateNewDirectory();
        }
        private void HandleRenameFromContext(object sender, RoutedEventArgs e)
        {
            Label_MouseDoubleClick(sender, null);
        }
        private void HandleDeleteFromContext(object sender, RoutedEventArgs e)
        {
            DeleteSelectedItem();
        }


        private void MainWindow_KeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                switch (e.Key)
                {
                    case Key.O:
                        Btn_OpenDocunemt_Click(sender, e);
                        break;
                    case Key.S:
                        Btn_SaveDocument_Click(sender, e);
                        break;
                    case Key.N:
                        Btn_CreateDocument_Click(sender, e);
                        break;
                    case Key.OemTilde:
                        Btn_DocBrowserToggler_Click(sender, null);
                        break;
                    case Key.LeftCtrl: 
                    case Key.RightCtrl:
                        this.Ctrl_Pressed = true;
                        break;
                    case Key.X:
                        
                        break;
                }
            }
        }




        private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            var w = this.Width;
            if (docBrowserOpened)
            {
                docPanelWidth = 300;
                if (w < 1200)
                {
                    docPanelWidth = w / 4;
                }
                if (w < 800)
                {
                    docPanelWidth = 200;
                }
                Panel_DocBrowser.Width = docPanelWidth;
                Panel_Body.Width = w - docPanelWidth;
                mainPanelWidth = w - docPanelWidth;
            } else
            {
                docPanelWidth = 0;
                Panel_DocBrowser.Width = 0;
                Panel_Body.Width = w;
                mainPanelWidth = w;
            }

            if (toolBoxOpened)
            {
                if (mainPanelWidth > 700)
                {
                    toolPanelWidth = 300;
                } else
                {
                    toolPanelWidth = 200;
                }
            }
            else
            {
                toolPanelWidth = 0;
            }

            Panel_ToolBox.Width = toolPanelWidth;
        }

        //private void InputTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        //{
        //    OutputTextBlock.Text = InputTextBox.Text;
        //}

        //private void StartClock()
        //{
        //    DispatcherTimer timer = new DispatcherTimer();
        //    timer.Interval = TimeSpan.FromSeconds(1);
        //    timer.Tick += Timer_Tick;
        //    timer.Start();
        //}

        //private void Timer_Tick(object sender, EventArgs e)
        //{
        //    TimeTextBlock.Text = DateTime.Now.ToString("HH:mm:ss");
        //}

        private void Btn_ToolBoxToggler_Click(object sender, RoutedEventArgs e)
        {
            toolBoxOpened = !toolBoxOpened;
            if (toolBoxOpened)
            {
                Panel_ToolBox.Visibility = Visibility.Visible;
                Panel_ToolBox.Width = 300;
            }
            else
            {
                Panel_ToolBox.Visibility = Visibility.Hidden;
                Panel_ToolBox.Width = 0;
            }
        }

        private void Btn_DocBrowserToggler_Click(object sender, RoutedEventArgs e)
        {
            
            docBrowserOpened = !docBrowserOpened;
            if (docBrowserOpened)
            {
                Panel_DocBrowser.Visibility = Visibility.Visible;
                Panel_DocBrowser.Width = 300;
                Btn_DocBrowserToggler.Background = new SolidColorBrush(Colors.Gray);
                Btn_DocBrowserIcon.Fill = new SolidColorBrush(Colors.Gainsboro);
            } else
            {
                Panel_DocBrowser.Visibility = Visibility.Hidden;
                Panel_DocBrowser.Width = 0;
                Btn_DocBrowserToggler.Background = new SolidColorBrush(Colors.Transparent);
                Btn_DocBrowserIcon.Fill = new SolidColorBrush(Colors.DimGray);

            }
            MainWindow_SizeChanged(sender, null);
        }

        private void Btn_CreateDocument_Click(object sender, RoutedEventArgs e)
        {


            // Запрашиваем у пользователя имя новой книги и путь для сохранения архива
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "Markdown Book (*.mdbx)|*.mdbx",
                DefaultExt = ".mdbx"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                string bookTitle = "New Book"; // Можно запросить у пользователя
                bookService.CreateNewBook(bookTitle, saveFileDialog.FileName);
            }
        }

        private void Btn_OpenDocunemt_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Markdown Book (*.mdbx)|*.mdbx",
                DefaultExt = ".mdbx"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                OpenBook_Action(openFileDialog.FileName);
                
            }

            
        }

        public void OpenBook_Action(string filePath)
        {
            try
            {
                var metadata = bookService.OpenBook(filePath);
                LoadInitialPreview();
                RefreshDocTree();
                //UpdateWebViewImageMappingAsync();
                // Обновите UI с информацией о книге (название, автор и т.д.)
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии книги: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshDocTree()
        {
            DocumentTreeView.Items.Clear();

            // Сначала собираем все элементы с их путями
            var fileItems = new List<FileSystemInfo>();
            var directoryItems = new List<DirectoryInfo>();

            foreach (var item in bookService.DocumentFiles)
            {
                if (item is FileInfo fileInfo)
                    fileItems.Add(fileInfo);
                else if (item is DirectoryInfo dirInfo)
                    directoryItems.Add(dirInfo);
            }

            // Создаем словарь для быстрого доступа по полному пути
            var allItems = new Dictionary<string, TreeViewItem>();

            // Создаем элементы для всех директорий и файлов
            foreach (var item in bookService.DocumentFiles)
            {
                if (item is FileSystemInfo fsItem)
                {
                    var treeItem = new TreeViewItem
                    {
                        Header = fsItem.Name,
                        Tag = fsItem
                    };
                    SetIconForItem(treeItem, fsItem);

                    treeItem.MouseDoubleClick += TreeItem_MouseDoubleClick;
                    //treeItem.Selected += TreeItem_Selected;
                    treeItem.Expanded += TreeItem_Expanded;
                    treeItem.Collapsed += TreeItem_Collapsed;

                    treeItem.MouseEnter += TreeItem_MouseEnter;
                    treeItem.MouseLeave += TreeItem_MouseLeave;

                    allItems[fsItem.FullName] = treeItem;

                    treeItem.PreviewMouseDown += TreeItem_PreviewMouseDown;
                    treeItem.Drop += TreeItem_Drop;
                    treeItem.DragOver += TreeItem_DragOver;
                    treeItem.MouseUp += TreeItem_MouseUp;

                    treeItem.IsExpanded = bookService.IsDirectoryOpened(fsItem.FullName);
                }
            }

            // Строим иерархию
            foreach (var item in bookService.DocumentFiles)
            {
                if (item is FileSystemInfo fsItem)
                {
                    var treeItem = allItems[fsItem.FullName];

                    // Проверяем, есть ли родительская папка
                    string parentPath;
                    if (fsItem is DirectoryInfo dir)
                        parentPath = dir.Parent?.FullName ?? "";
                    else if (fsItem is FileInfo file)
                        parentPath = file.DirectoryName ?? "";
                    else
                        parentPath = "";

                    // Если есть родитель и он существует в нашем словаре, добавляем как подэлемент
                    if (!string.IsNullOrEmpty(parentPath) && allItems.ContainsKey(parentPath))
                    {
                        var parentItem = allItems[parentPath];
                        parentItem.Items.Add(treeItem);
                    }
                    else
                    {
                        // Корневой элемент
                        DocumentTreeView.Items.Add(treeItem);
                    }
                }
            }
        }

        private void TreeItem_MouseUp(object sender, MouseButtonEventArgs e)
        {
            this.DraggedItem = null;
        }

        private void TreeItem_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent("FileSystemItem"))
            {
                e.Effects = DragDropEffects.Move;
                e.Handled = true;
            }
        }

        // Перемещение не в корень
        private void TreeItem_Drop(object sender, DragEventArgs e)
        {
            try
            {

                if (e.Data.GetDataPresent("FileSystemItem") && DraggedItem != null)
                {
                    var currentPoint = e.GetPosition(DocumentTreeView);
                    var delta = Point.Subtract(currentPoint, _dragStartPoint.Value);

                    // Используем системный порог — это важно!
                    if (Math.Abs(delta.X) > SystemParameters.MinimumHorizontalDragDistance * 20 ||
                        Math.Abs(delta.Y) > SystemParameters.MinimumVerticalDragDistance * 4)
                    {

                        //var draggedItem = e.Data.GetData("FileSystemItem");
                        var targetItem = (sender as TreeViewItem);

                        //var targetItem = sender as TreeViewItem;
                        if (targetItem != null && DraggedItem != null)
                        {
                            // Drop file to the root of the document
                            var targetDir = targetItem.Tag as FileSystemInfo;
                            var movedItem = DraggedItem as FileSystemInfo;

                            var itemName = movedItem.Name;

                            var src = movedItem.FullName;


                            var dest = Path.Combine(targetDir.FullName, itemName);
                            if (targetDir.Extension != string.Empty)
                            {
                                dest = Path.Combine(Path.GetDirectoryName(targetDir.FullName), itemName);
                            }

                            if (src == dest) { return; }

                            try
                            {
                                if (movedItem.Extension == string.Empty)
                                {
                                    // Move dir
                                    Directory.Move(src, dest);
                                }
                                else
                                {
                                    // Move file
                                        File.Move(src,dest);
                                }
                            }
                            finally
                            {
                                bookService.ScanDocumentFiles();
                                this.RefreshDocTree();
                            }
                        }
                        this.DraggedItem = null;
                        this.TreeItem_Hovered = true;

                    }

                    // Обработка перемещения
                    //MoveItem(draggedItem, targetItem);
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void TreeItem_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            var treeViewItem = sender as TreeViewItem;
            if (treeViewItem != null
                // Только левая кнопка
                && e.RightButton == MouseButtonState.Released
                && e.MiddleButton == MouseButtonState.Released
                && this.DraggedItem != null
                )
            {
                    // Начинаем drag operation
                    DataObject data = new DataObject("FileSystemItem", DraggedItem);
                    DragDrop.DoDragDrop(treeViewItem, data, DragDropEffects.Move);
                
            }
        }

        private void DocumentTreeView_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Released)
            {
                this.DraggedItem = null;
                return;
            };
            // Запоминаем стартовую точку и элемент
            var tvItem = ExtraData.FindAncestor<TreeViewItem>(e.OriginalSource as DependencyObject);
            if (tvItem?.Tag is FileSystemInfo item)
            {
                _dragStartPoint = e.GetPosition(DocumentTreeView);
                _dragItem = item;
                //e.Handled = true;
            }

            // Находим точный TreeViewItem под курсором
            var originalSource = e.OriginalSource as DependencyObject;
            var treeViewItem = ExtraData.FindAncestor<TreeViewItem>(originalSource);

            if (treeViewItem == null)
            {
                this.DraggedItem = null;
                return;
            };
            // Сохраняем кликнутый элемент
            var _clickedItem = treeViewItem;
            this.DraggedItem = _clickedItem.Tag as FileSystemInfo;

            // Не запускаем DragDrop здесь — только запоминаем!
            // Запускать будем по MouseMove + условию (см. ниже)
        }

        private void DocumentTreeView_MouseUp(object sender, MouseButtonEventArgs e)
        {
            this.DraggedItem = null;
        }

        private void DocumentTreeView_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            this.DraggedItem = null;
            // Сбрасываем состояние при отпускании — даже если не было drag
            _dragStartPoint = null;
            _dragItem = null;
        }

        private void DocumentTreeView_MouseMove(object sender, MouseEventArgs e)
        {
            if (
                e.LeftButton == MouseButtonState.Released
                && e.RightButton == MouseButtonState.Released
                && e.MiddleButton == MouseButtonState.Released
                )
            {
                this.DraggedItem = null;
            }
        }

        private void DocumentTreeView_Drop(object sender, DragEventArgs e)
        {
            if (this.TreeItem_Hovered)
            {
                this.DraggedItem = null;
                return;
            }
            var currentPoint = e.GetPosition(DocumentTreeView);
            var delta = Point.Subtract(currentPoint, _dragStartPoint.Value);

            // Используем системный порог — это важно!
            if (Math.Abs(delta.X) > SystemParameters.MinimumHorizontalDragDistance * 20 ||
                Math.Abs(delta.Y) > SystemParameters.MinimumVerticalDragDistance * 4)
            {
                if (e.Data.GetDataPresent("FileSystemItem") && this.DraggedItem != null && !this.TreeItem_Hovered)
                {
                    //var draggedItem = e.Data.GetData("FileSystemItem");
                    var targetItem = sender as TreeViewItem;
                    if (targetItem == null && DraggedItem != null)
                    {
                        // Drop file to the root of the document
                        var sourceDir = bookService.GetSourceDirectory();
                        var movedItem = DraggedItem as FileSystemInfo;

                        var itemName = movedItem.Name;

                        var src = movedItem.FullName;
                        var dest = Path.Combine(sourceDir, itemName);

                        if (src == dest) { return; }

                        try
                        {
                            if (movedItem.Extension == string.Empty)
                            {
                                // Move dir
                                Directory.Move(src, dest);
                            }
                            else
                            {
                                // Move file
                                File.Move(src, dest);
                            }

                        }
                        finally
                        {
                            bookService.ScanDocumentFiles();
                            this.RefreshDocTree();
                        }
                    }
                    this.DraggedItem = null;
                    this.TreeItem_Hovered = true;
                }
            } else
            {
                return;
            }
        }



        private void TreeItem_MouseLeave(object sender, MouseEventArgs e)
        {
            this.TreeItem_Hovered = false;
            // Очищаем временное поле при выходе курсора
            //HoveredTreeItem = null;
        }

        private void TreeItem_MouseEnter(object sender, MouseEventArgs e)
        {
            this.TreeItem_Hovered = true;
            // Получаем элемент, на который наведен курсор
            var treeViewItem = sender as TreeViewItem;

            if (treeViewItem != null)
            {
                // Сохраняем в временное поле
                HoveredTreeItem = treeViewItem.Tag as FileSystemInfo;

                // Опционально: можно также получить путь напрямую
                // var filePath = GetFilePathFromItem(HoveredTreeItem);
            }
        }

        private void TreeItem_Collapsed(object sender, RoutedEventArgs e)
        {
                this.DraggedItem = null;
            var item = e.OriginalSource as TreeViewItem;
            if (item != null && item.Tag is DirectoryInfo directory)
            {
                // Удаляем директорию из списка открытых
                bookService.RemoveOpenedDirectory(directory.FullName);

                // Обновляем иконку на закрытую
                UpdateDirectoryIcon(item, false);
            }
        }

        private void TreeItem_Expanded(object sender, RoutedEventArgs e)
        {
                this.DraggedItem = null;
            var item = e.OriginalSource as TreeViewItem;
            if (item != null && item.Tag is DirectoryInfo directory)
            {
                // Добавляем директорию в список открытых
                bookService.AddOpenedDirectory(directory.FullName);

                // Обновляем иконку на открытую
                UpdateDirectoryIcon(item, true);
            }
        }

        private void UpdateDirectoryIcon(TreeViewItem item, bool isOpened)
        {
            var stackPanel = item.Header as StackPanel;
            if (stackPanel != null)
            {
                var iconTextBlock = stackPanel.Children[0] as TextBlock;
                if (iconTextBlock != null)
                {
                    // Для открытой папки: E839 (или другая иконка для открытой папки)
                    // Для закрытой папки: E838 (или другая иконка для закрытой папки)

                    // diskette = "\uE74E"
                    iconTextBlock.Text = isOpened ? "\uE838" : "\uE188";
                }
            }
        }








      

        private void SetIconForItem(TreeViewItem treeItem, FileSystemInfo fsItem)
        {
            var stackPanel = new StackPanel { Orientation = Orientation.Horizontal };

            TextBlock icon = null;

            if (fsItem is DirectoryInfo)
            {
                // Пытаемся использовать Segoe MDL2
                try
                {
                    icon = new TextBlock
                    {
                        Text = "\uE838",
                        FontFamily = new FontFamily("Segoe MDL2 Assets"),
                        FontSize = 14,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 3, 0)
                    };
                }
                catch
                {
                    // Если Segoe MDL2 не доступен, используем эмодзи как запасной вариант
                    icon = new TextBlock
                    {
                        Text = "📁",
                        FontFamily = new FontFamily("Segoe UI Emoji"),
                        FontSize = 14,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 3, 0)
                    };
                }
            }
            else if (fsItem is FileInfo)
            {
                try
                {
                    icon = new TextBlock
                    {
                        Text = "\uE8A5",
                        FontFamily = new FontFamily("Segoe MDL2 Assets"),
                        FontSize = 14,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 3, 0)
                    };
                }
                catch
                {
                    icon = new TextBlock
                    {
                        Text = "📄",
                        FontFamily = new FontFamily("Segoe UI Emoji"),
                        FontSize = 14,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 3, 0)
                    };
                }
            }

            if (icon != null)
            {
                stackPanel.Children.Add(icon);
            }

            var textBlock = new TextBlock { Text = fsItem.Name };
            stackPanel.Children.Add(textBlock);

            treeItem.Header = stackPanel;
        }

        private void TreeItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is TreeViewItem selectedItem)
            {
                string filePath = selectedItem.Tag?.ToString();
                if (!string.IsNullOrEmpty(filePath))
                {
                    bookService.activeDocument = filePath;
                    bookService.activeDirectory = System.IO.Path.GetDirectoryName(filePath);

                    MessageBox.Show($"Выбран файл: {filePath}");
                }
            }
        }

        private void Btn_SaveDocument_Click(object sender, RoutedEventArgs e)
        {
            bookService.SaveBook();
        }

        private void DocumentTreeView_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = DragDropEffects.Move;
            e.Handled = true;

        }







        private void DocumentTreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue == null) return;

            fileNameInHeader.Visibility = Visibility.Visible;
            fileNameEditorBlock.Visibility = Visibility.Hidden;
            editNameMode = false;
            newFileName = "";

            var treeViewItem = e.NewValue as TreeViewItem;
            if (treeViewItem != null && treeViewItem.Tag != null)
            {
                var selectedItem = treeViewItem.Tag as FileSystemInfo;
                if (selectedItem != null)
                {
                    DraggedItem = selectedItem;
                    // Проверяем тип элемента и обновляем сервис
                    if (selectedItem is FileInfo fileInfo)
                    {
                        string filePath = fileInfo.FullName;
                        fileNameInHeader.Text = fileInfo.Name;
                        Panel_Body.Visibility = Visibility.Visible;
                        bookService.SetActiveDocument(filePath);
                        bookService.SetActiveDirectory(Path.GetDirectoryName(filePath));
                        this.content = bookService.LoadContent();
                        if (!this.content.EndsWith(ExtraData.NUNS))
                        {
                            this.content += ExtraData.NUNS;
                        }
                        //MessageBox.Show($"Выбран файл: {filePath}");
                    }
                    else if (selectedItem is DirectoryInfo dirInfo)
                    {
                        string dirPath = dirInfo.FullName;
                        fileNameInHeader.Text = "/" + dirInfo.Name + "/";
                        bookService.SetActiveDocument(null);
                        bookService.SetActiveDirectory(dirPath);
                        Panel_Body.Visibility = Visibility.Hidden;
                        this.content = string.Empty;
                        //MessageBox.Show($"Выбрана директория: {dirPath}");
                    }
                }
            }
                        markdownEditor.Text = this.content;
        }

        private void DocumentTreeView_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Right)
            {
                // Показываем контекстное меню
                contextMenu.IsOpen = true;
            }
        }



        private void CreateNewFile()
        {
            try
            {
                string fileName = Microsoft.VisualBasic.Interaction.InputBox("Введите имя файла:", "Создание файла", "New Item.md");
                if (!string.IsNullOrEmpty(fileName))
                {
                    // Проверяем, есть ли расширение .md в названии файла
                    if (!fileName.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                    {
                        fileName += ".md"; // Добавляем .md если его нет
                    }

                    // Создаем физический файл
                    string fullPath = Path.Combine(bookService.activeDirectory, fileName);
                    File.Create(fullPath).Dispose();

                    // Добавляем в дерево
                    var newItem = new FileSystemItem
                    {
                        Name = fileName,
                        Path = fullPath,
                        IsDirectory = false
                    };

                    //_selectedItem.Children.Add(newItem);
                    bookService.ScanDocumentFiles();
                    RefreshDocTree();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания файла: {ex.Message}");
            }
        }

        private void CreateNewDirectory()
        {
            try
            {
                string dirName = Microsoft.VisualBasic.Interaction.InputBox("Введите имя папки:", "Создание папки", "Новая папка");
                if (!string.IsNullOrEmpty(dirName))
                {
                    // Создаем физическую папку
                    string fullPath = Path.Combine(bookService.activeDirectory, dirName);
                    Directory.CreateDirectory(fullPath);

                    // Добавляем в дерево
                    //var newItem = new FileSystemItem
                    //{
                    //    Name = dirName,
                    //    FullPath = fullPath,
                    //    IsDirectory = true,
                    //    Children = new ObservableCollection<FileSystemItem>()
                    //};

                    //_selectedItem.Children.Add(newItem);
                    bookService.ScanDocumentFiles();
                    RefreshDocTree();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания папки: {ex.Message}");
            }
        }

        //private void RenameSelectedItem(object sender, EventArgs e)
        //{
        //    Label_MouseDoubleClick(sender, null);
        //}

        private async void DeleteSelectedItem()
        {
            await webPreview.ExecuteScriptAsync(@"
                var img = new Image();
                img.src = 'http://" + bookService.Domain + @"/image.png';
                img.onload = () => console.log('✅ Image loaded!');
                img.onerror = () => console.log('❌ Image failed to load:', img.src);
                document.body.appendChild(img);
            ");
            //if (_selectedItem == null) return;

            //if (MessageBox.Show($"Удалить {_selectedItem.Name}?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            //{
            //    try
            //    {
            //        if (_selectedItem.IsDirectory)
            //            Directory.Delete(_selectedItem.FullPath, true);
            //        else
            //            File.Delete(_selectedItem.FullPath);

            //        // Удаляем из дерева (если нужно)
            //        var parent = FindParentNode(_selectedItem);
            //        if (parent != null && parent.Children.Contains(_selectedItem))
            //        {
            //            parent.Children.Remove(_selectedItem);
            //        }
            //    }
            //    catch (Exception ex)
            //    {
            //        MessageBox.Show($"Ошибка удаления: {ex.Message}");
            //    }
            //}
        }

        private void markdownEditor_TextChanged(object sender, EventArgs e)
        {
            
                var markdownText = markdownEditor.Text;
            if (!markdownText.EndsWith(ExtraData.NUNS))
            {
                // Убираем все существующие конечные переносы и добавляем 4 новых
                var cleanText = markdownText.TrimEnd('\n');
                this.content = cleanText + ExtraData.NUNS;
                
            }
            else
            {
                this.content = markdownText;
            }

            //this.content = markdownText;
             UpdatePreview();
        }

        private async void UpdatePreview()
        {
            try
            {
                // Конвертируем Markdown в HTML
                string markdown = this.content;
                var pipeline = new MarkdownPipelineBuilder()
                .UsePipeTables()
                
                .UseAutoLinks()           // необязательно, но удобно
                .UseTaskLists()           // если хочешь чекбоксы
                .UseEmojiAndSmiley()      // 😎
                .UseAdvancedExtensions()  // остальное: bold, italic, lists и т.д.
                .Build();


                string html = Markdig.Markdown.ToHtml(markdown, pipeline);

                // Добавляем базовую стилизацию для красивого отображения

                try
                {
                    if (webPreview.CoreWebView2 != null)
                    {
                        string escapedHtml = html
                       .Replace(@"\", @"\\")
                       .Replace("'", @"\'")
                       .Replace("\r", @"\r")
                       .Replace("\n", @"\n");
                        await webPreview.ExecuteScriptAsync($"updatePreview('{escapedHtml}');");

                        // Передаем строку как аргумент
                        //webPreview.InvokeScript("eval", new object[] {
                        //    $"window.processText('{html}');"
                        //});

                        // Или вызываем функцию с аргументом
                        //webPreview.InvokeScript("processText", new object[] { html });
                        return;
                    }

                } catch (Exception ex)
                    {
                        
                    var a = ex.Message;
                    }

                string fullHtml = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Markdown Preview</title>
    <script ssrc='https://cdnjs.cloudflare.com/ajax/libs/prism/1.29.0/components/prism-core.min.js'></script>
    <script ssrc='https://cdnjs.cloudflare.com/ajax/libs/prism/1.29.0/plugins/autoloader/prism-autoloader.min.js'></script>
    <link srel='stylesheet' shref='https://cdnjs.cloudflare.com/ajax/libs/prism/1.29.0/themes/prism-tomorrow.min.css'>
    <style>
        body {{ 
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            line-height: 1.6;
            color: #333;
            margin: 20px;
            background-color: #fff;
            min-height: 500px;
        }}
        h1, h2, h3 {{ 
            color: #2c5aa0; 
            margin-top: 24px; 
            margin-bottom: 16px; 
        }}
        code {{ 
            background-color: #f4f4f4; 
            padding: 2px 4px; 
            border-radius: 3px; 
            font-family: 'Consolas', monospace;
        }}
        pre {{ 
            background-color: #f4f4f4; 
            padding: 12px; 
            border-radius: 5px; 
            overflow-x: auto;
            margin: 10px 0;
        }}
        table {{ 
            border-collapse: collapse; 
            width: 100%; 
            margin: 10px 0;
        }}
        th, td {{ 
            border: 1px solid #ddd; 
            padding: 8px; 
            text-align: left;
        }}
        .content {{
               min-height: 500px;  
              }}
        .filler {{
                min-height: 400px;  
                height: 90vh;
              }}
    </style>
</head>
<body>
<div class='content' id='_HTML_PREV_CONTENT'>
    {html}
</div>
<div 
    class='filler'></div>
    <script>
        // Функция для обновления содержимого с параметром
        function updatePreview(text) {{
            document.getElementById('_HTML_PREV_CONTENT').innerHTML = text;
            console.log(text);
        }}
        
        // Функция для получения данных обратно в C#
        function getPreviewText() {{
            return document.getElementById('_HTML_PREV_CONTENT').innerText || '';
        }}
    </script>
</body>
</html>";



                    // Отображаем веб-браузере
                    webPreview.NavigateToString(fullHtml);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обновлении предпросмотра: {ex.Message}");
            }
        }



        private void FileNameInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            newFileName = FileNameInput.Text;
        }

        private void Btn_SaveFileName_Click(object sender, RoutedEventArgs e)
        {
            if (bookService.activeDocument != null)
            {
                // File rename
                if (!newFileName.EndsWith(".md"))
                {
                    newFileName += ".md";
                }
                var ndir = Path.Combine(bookService.activeDirectory, newFileName);
                File.Move(bookService.activeDocument, ndir);
                bookService.SetActiveDocument(ndir);
                fileNameInHeader.Text = newFileName;
            } else
            {
                // Dir rename
                Directory.Move(bookService.activeDirectory, Path.Combine(Path.GetDirectoryName(bookService.activeDirectory), newFileName));
                bookService.SetActiveDirectory(Path.Combine(Path.GetDirectoryName(bookService.activeDirectory), newFileName));
                fileNameInHeader.Text = "/" + newFileName + "/";

            }

            fileNameInHeader.Visibility = Visibility.Visible;
            fileNameEditorBlock.Visibility = Visibility.Hidden;
            editNameMode = false;
            newFileName = "";

            bookService.ScanDocumentFiles();
            this.RefreshDocTree();

            
        }

        private void Btn_DiscardSaveFileName_Click(object sender, RoutedEventArgs e)
        {
            fileNameInHeader.Visibility = Visibility.Visible;
            fileNameEditorBlock.Visibility = Visibility.Hidden;
            editNameMode = false;
            newFileName = "";
        }

        private void Label_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            newFileName = bookService.activeDocument != null ? bookService.activeDocument : bookService.activeDirectory;
            if (newFileName != string.Empty)
            {
                string fileName = Path.GetFileName(newFileName);

                // Убираем расширение если это файл
                if (Path.HasExtension(fileName))
                {
                    fileName = Path.GetFileNameWithoutExtension(fileName);
                }

                fileNameInHeader.Visibility = Visibility.Hidden;
                fileNameEditorBlock.Visibility = Visibility.Visible;
                editNameMode = true;
                FileNameInput.Text = fileName;
                newFileName = fileName;
            }
        }

        private void DocumentTreeView_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Released)
            {
                this.DraggedItem = null;
                return;
            }
            //if (_dragStartPoint.HasValue && e.LeftButton == MouseButtonState.Pressed && _dragItem != null)
            //{
            //    var currentPoint = e.GetPosition(DocumentTreeView);
            //    var delta = Point.Subtract(currentPoint, _dragStartPoint.Value);

            //    // Используем системный порог — это важно!
            //    if (Math.Abs(delta.X) > SystemParameters.MinimumHorizontalDragDistance ||
            //        Math.Abs(delta.Y) > SystemParameters.MinimumVerticalDragDistance)
            //    {
            //        // Очищаем состояние, чтобы не запускать drag дважды
            //        var item = _dragItem;
            //        _dragStartPoint = null;
            //        _dragItem = null;
                    

            //        // Запускаем drag
            //        var data = new DataObject("FileSystemItem", item);
            //        DragDrop.DoDragDrop(DocumentTreeView, data, DragDropEffects.Move);
            //    } else
            //    {
            //        this.DraggedItem = null;
            //    }
            //}
        }







        //private void UpdatePreview()
        //{
        //    try
        //    {

        //        if (string.IsNullOrEmpty(this.content))
        //        {
        //            previewBox.Document.Blocks.Clear();
        //            return;
        //        }




        //        //// Конвертируем Markdown в HTML
        //        //var html = Markdown.ToHtml(this.content);

        //        //// Создаем новый документ для предпросмотра
        //        //var document = new System.Windows.Documents.FlowDocument();

        //        //// Добавляем содержимое (можно улучшить с помощью HTML парсера)
        //        //var paragraph = new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run(html));
        //        //document.Blocks.Add(paragraph);

        //        //previewBox.Document = document;
        //    }
        //    catch (Exception ex)
        //    {
        //        MessageBox.Show($"Ошибка при обновлении предпросмотра: {ex.Message}");
        //    }
        //}
    }
}