using System.Collections.ObjectModel;
using System.ComponentModel;

namespace StellaSoraModManager.Models;

/// <summary>
/// Represents a folder in the source directory for display and management
/// </summary>
public class SourceFolder : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private string _fullPath = string.Empty;
    private string _relativePath = string.Empty;
    private bool _isExpanded = true;
    private ObservableCollection<SourceFileEntry> _files = new();

    /// <summary>
    /// The folder name
    /// </summary>
    public string Name
    {
        get => _name;
        set
        {
            if (_name != value)
            {
                _name = value;
                OnPropertyChanged(nameof(Name));
            }
        }
    }

    /// <summary>
    /// The full absolute path to the folder
    /// </summary>
    public string FullPath
    {
        get => _fullPath;
        set
        {
            if (_fullPath != value)
            {
                _fullPath = value;
                OnPropertyChanged(nameof(FullPath));
            }
        }
    }

    /// <summary>
    /// The relative path from the source root
    /// </summary>
    public string RelativePath
    {
        get => _relativePath;
        set
        {
            if (_relativePath != value)
            {
                _relativePath = value;
                OnPropertyChanged(nameof(RelativePath));
            }
        }
    }

    /// <summary>
    /// Whether the folder is expanded in the UI
    /// </summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (_isExpanded != value)
            {
                _isExpanded = value;
                OnPropertyChanged(nameof(IsExpanded));
            }
        }
    }

    /// <summary>
    /// Files in this folder
    /// </summary>
    public ObservableCollection<SourceFileEntry> Files
    {
        get => _files;
        set
        {
            _files = value;
            OnPropertyChanged(nameof(Files));
            OnPropertyChanged(nameof(FileCount));
        }
    }

    /// <summary>
    /// Number of files in this folder
    /// </summary>
    public int FileCount => _files.Count;

    /// <summary>
    /// Whether this is the root folder
    /// </summary>
    public bool IsRoot => string.IsNullOrEmpty(RelativePath) || RelativePath == "(Root)";

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

