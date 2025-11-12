using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarkdownBook.Editor.UI.Models
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private string _searchText;
        private ObservableCollection<FileSystemItem> _fileTree;
        private ObservableCollection<TabItem> _openedTabs;
        private int _selectedTabIndex = 0;
        private string _currentContent;
        private string _previewUrl;
        private ObservableCollection<ImageItem> _currentImages;

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<FileSystemItem> FileTree
        {
            get => _fileTree;
            set
            {
                _fileTree = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<TabItem> OpenedTabs
        {
            get => _openedTabs;
            set
            {
                _openedTabs = value;
                OnPropertyChanged();
            }
        }

        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set
            {
                _selectedTabIndex = value;
                OnPropertyChanged();
            }
        }

        public string CurrentContent
        {
            get => _currentContent;
            set
            {
                _currentContent = value;
                OnPropertyChanged();
            }
        }

        public string PreviewUrl
        {
            get => _previewUrl;
            set
            {
                _previewUrl = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<ImageItem> CurrentImages
        {
            get => _currentImages;
            set
            {
                _currentImages = value;
                OnPropertyChanged();
            }
        }

        // Команды и методы
        public void CreateNewBook()
        {
            // Логика создания новой книги
        }

        public void OpenBook()
        {
            // Логика открытия книги
        }

        public void SaveBook()
        {
            // Логика сохранения книги
        }

        public void AddNewChapter()
        {
            // Логика добавления главы
        }

        public void InsertImage()
        {
            // Логика вставки изображения
        }

        public void LoadFile(string path)
        {
            // Загрузка файла для редактирования
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    // Вспомогательные классы
    public class FileSystemItem : INotifyPropertyChanged
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public ObservableCollection<FileSystemItem> Children { get; set; } = new ObservableCollection<FileSystemItem>();
        public bool IsDirectory { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public class TabItem : INotifyPropertyChanged
    {
        public string Title { get; set; }
        public string Content { get; set; }
        public string Path { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public class ImageItem : INotifyPropertyChanged
    {
        public string Name { get; set; }
        public string ThumbnailPath { get; set; }
        public string FullPath { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}