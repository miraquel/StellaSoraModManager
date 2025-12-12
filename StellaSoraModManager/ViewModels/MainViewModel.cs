using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;
using StellaSoraModManager.Models;
using StellaSoraModManager.Services;

namespace StellaSoraModManager.ViewModels;

/// <summary>
/// Main ViewModel for the Stella Sora Mod Manager application
/// </summary>
public class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly StateService _stateService;
    private readonly FileSwapService _fileSwapService;
    private SwapState _state;
    private FileSystemWatcher? _fileWatcher;
    private bool _isDisposed;

    private string _targetPath = string.Empty;
    private string _sourcePath = string.Empty;
    private bool _isSwapActive;
    private string _statusMessage = "Ready";
    private ObservableCollection<SourceFileEntry> _sourceFiles = [];
    private ObservableCollection<SourceFolder> _sourceFolders = [];
    private ICollectionView? _sourceFilesView;
    private SourceFileEntry? _selectedFile;
    private SourceFolder? _selectedFolder;
    private string _newFolderName = string.Empty;
    private Dictionary<string, List<string>> _duplicateFiles = new();
    private bool _hasDuplicates;

    public MainViewModel()
    {
        _stateService = new StateService();
        _fileSwapService = new FileSwapService();
        _state = new SwapState();

        // Initialize commands
        BrowseTargetCommand = new RelayCommand(BrowseTarget, CanBrowsePaths);
        BrowseSourceCommand = new RelayCommand(BrowseSource, CanBrowsePaths);
        ToggleSwapCommand = new RelayCommand(ToggleSwap, CanToggleSwap);
        RefreshFilesCommand = new RelayCommand(RefreshSourceFiles);
        SyncFilesCommand = new RelayCommand(SyncNewFiles, CanSyncFiles);
        CreateFolderCommand = new RelayCommand(CreateFolder, CanCreateFolder);
        DeleteFolderCommand = new RelayCommand(DeleteFolder, CanDeleteFolder);

        // Load saved state
        LoadState();
    }

    #region Properties

    public string TargetPath
    {
        get => _targetPath;
        set
        {
            if (_targetPath != value)
            {
                _targetPath = value;
                OnPropertyChanged(nameof(TargetPath));
                OnPropertyChanged(nameof(CanModifyPaths));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string SourcePath
    {
        get => _sourcePath;
        set
        {
            if (_sourcePath != value)
            {
                _sourcePath = value;
                OnPropertyChanged(nameof(SourcePath));
                OnPropertyChanged(nameof(CanModifyPaths));
                CommandManager.InvalidateRequerySuggested();
                SetupFileWatcher();
                RefreshSourceFiles();
            }
        }
    }

    public bool IsSwapActive
    {
        get => _isSwapActive;
        set
        {
            if (_isSwapActive != value)
            {
                _isSwapActive = value;
                OnPropertyChanged(nameof(IsSwapActive));
                OnPropertyChanged(nameof(CanModifyPaths));
                OnPropertyChanged(nameof(SwapButtonText));
                OnPropertyChanged(nameof(StatusIndicatorColor));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set
        {
            if (_statusMessage != value)
            {
                _statusMessage = value;
                OnPropertyChanged(nameof(StatusMessage));
            }
        }
    }

    public string SwapButtonText => IsSwapActive ? "Turn OFF" : "Turn ON";

    public string StatusIndicatorColor => IsSwapActive ? "#4CAF50" : "#F44336";

    public bool CanModifyPaths => !IsSwapActive;

    public ObservableCollection<SourceFileEntry> SourceFiles
    {
        get => _sourceFiles;
        set
        {
            _sourceFiles = value;
            OnPropertyChanged(nameof(SourceFiles));
            
            // Create collection view for grouping
            SourceFilesView = CollectionViewSource.GetDefaultView(_sourceFiles);
            SourceFilesView.GroupDescriptions.Clear();
            SourceFilesView.GroupDescriptions.Add(new PropertyGroupDescription("FolderPath"));
        }
    }

    public ICollectionView? SourceFilesView
    {
        get => _sourceFilesView;
        private set
        {
            _sourceFilesView = value;
            OnPropertyChanged(nameof(SourceFilesView));
        }
    }

    public int TotalFileCount => _sourceFiles.Count;

    public int TrackedFileCount => _state.TrackedFiles.Count;

    public ObservableCollection<SourceFolder> SourceFolders
    {
        get => _sourceFolders;
        set
        {
            _sourceFolders = value;
            OnPropertyChanged(nameof(SourceFolders));
        }
    }

    public SourceFileEntry? SelectedFile
    {
        get => _selectedFile;
        set
        {
            _selectedFile = value;
            OnPropertyChanged(nameof(SelectedFile));
        }
    }

    public SourceFolder? SelectedFolder
    {
        get => _selectedFolder;
        set
        {
            _selectedFolder = value;
            OnPropertyChanged(nameof(SelectedFolder));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string NewFolderName
    {
        get => _newFolderName;
        set
        {
            _newFolderName = value;
            OnPropertyChanged(nameof(NewFolderName));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool HasDuplicates
    {
        get => _hasDuplicates;
        set
        {
            _hasDuplicates = value;
            OnPropertyChanged(nameof(HasDuplicates));
            OnPropertyChanged(nameof(DuplicateWarningText));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public Dictionary<string, List<string>> DuplicateFiles
    {
        get => _duplicateFiles;
        set
        {
            _duplicateFiles = value;
            OnPropertyChanged(nameof(DuplicateFiles));
            OnPropertyChanged(nameof(DuplicateWarningText));
        }
    }

    public string DuplicateWarningText
    {
        get
        {
            if (!HasDuplicates || DuplicateFiles.Count == 0)
                return string.Empty;

            var warnings = DuplicateFiles.Select(kv => 
                $"• {kv.Key} ({kv.Value.Count} copies)").ToList();
            
            return $"⚠️ Duplicate filenames found:\n{string.Join("\n", warnings)}";
        }
    }

    #endregion

    #region Commands

    public ICommand BrowseTargetCommand { get; }
    public ICommand BrowseSourceCommand { get; }
    public ICommand ToggleSwapCommand { get; }
    public ICommand RefreshFilesCommand { get; }
    public ICommand SyncFilesCommand { get; }
    public ICommand CreateFolderCommand { get; }
    public ICommand DeleteFolderCommand { get; }

    #endregion

    #region Command Methods

    private bool CanBrowsePaths()
    {
        return !IsSwapActive;
    }

    private bool CanToggleSwap()
    {
        // Can toggle if paths are valid OR if swap is already active (to turn it off)
        if (IsSwapActive)
        {
            return true;
        }
        
        // Cannot swap if there are duplicate filenames in source
        if (HasDuplicates)
        {
            return false;
        }
        
        return _fileSwapService.ValidatePaths(TargetPath, SourcePath);
    }

    private void BrowseTarget()
    {
        var folderPath = BrowseForFolder("Select Target Folder");
        if (!string.IsNullOrEmpty(folderPath))
        {
            TargetPath = folderPath;
            StatusMessage = $"Target path set: {folderPath}";
            SaveCurrentPaths();
        }
    }

    private void BrowseSource()
    {
        var folderPath = BrowseForFolder("Select Source (Mod) Folder");
        if (!string.IsNullOrEmpty(folderPath))
        {
            SourcePath = folderPath;
            StatusMessage = $"Source path set: {folderPath}";
            SaveCurrentPaths();
        }
    }

    private void ToggleSwap()
    {
        try
        {
            if (IsSwapActive)
            {
                // Turn OFF - Deactivate swap
                StatusMessage = "Deactivating swap...";
                _state = _fileSwapService.DeactivateSwap(_state);
                IsSwapActive = false;
                StatusMessage = "Swap deactivated. Original files restored.";
            }
            else
            {
                // Turn ON - Activate swap
                StatusMessage = "Activating swap...";
                _state.TargetPath = TargetPath;
                _state.SourcePath = SourcePath;
                _state = _fileSwapService.ActivateSwap(_state);
                IsSwapActive = true;
                StatusMessage = $"Swap activated. {_state.TrackedFiles.Count} files copied, {_state.BackedUpFiles.Count} files backed up.";
            }

            // Save state after any toggle
            _stateService.SaveState(_state);
            OnPropertyChanged(nameof(TrackedFileCount));
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            MessageBox.Show($"An error occurred:\n\n{ex.Message}", "Error", 
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private bool CanSyncFiles()
    {
        // Can only sync when swap is active
        return IsSwapActive && !string.IsNullOrEmpty(SourcePath) && Directory.Exists(SourcePath);
    }

    private void SyncNewFiles()
    {
        try
        {
            if (!IsSwapActive)
            {
                StatusMessage = "Swap must be active to sync files.";
                return;
            }

            // Get all current source files (flattened by filename)
            var allSourceFiles = Directory.GetFiles(SourcePath, "*", SearchOption.AllDirectories);
            var currentSourceFileNames = new HashSet<string>(
                allSourceFiles.Select(Path.GetFileName)!,
                StringComparer.OrdinalIgnoreCase
            );

            // Get already tracked filenames
            var trackedFileNames = new HashSet<string>(
                _state.TrackedFiles,
                StringComparer.OrdinalIgnoreCase
            );

            // Find new files (in source but not yet tracked)
            var newFiles = allSourceFiles
                .Where(f => !trackedFileNames.Contains(Path.GetFileName(f)!))
                .ToList();

            if (newFiles.Count == 0)
            {
                StatusMessage = "No new files to sync.";
                RefreshSourceFiles();
                return;
            }

            // Check for duplicates among new files
            var newFileNames = newFiles.Select(Path.GetFileName).ToList();
            var duplicateNewFiles = newFileNames
                .GroupBy(f => f, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateNewFiles.Count > 0)
            {
                StatusMessage = $"Cannot sync: duplicate filenames found among new files: {string.Join(", ", duplicateNewFiles)}";
                MessageBox.Show($"Duplicate filenames found among new files:\n{string.Join("\n", duplicateNewFiles)}\n\nResolve duplicates before syncing.",
                    "Duplicate Files", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int syncedCount = 0;
            int backedUpCount = 0;

            foreach (var sourceFile in newFiles)
            {
                var fileName = Path.GetFileName(sourceFile);
                var targetFile = Path.Combine(TargetPath, fileName);

                // Check if target has a file with the same name (needs backup)
                if (File.Exists(targetFile) && !_state.BackedUpFiles.Contains(fileName))
                {
                    // Backup the existing target file
                    var backupFile = Path.Combine(_state.BackupPath, fileName);
                    
                    // Ensure backup directory exists
                    var backupDir = Path.GetDirectoryName(backupFile);
                    if (!string.IsNullOrEmpty(backupDir) && !Directory.Exists(backupDir))
                    {
                        Directory.CreateDirectory(backupDir);
                    }

                    File.Move(targetFile, backupFile, true);
                    _state.BackedUpFiles.Add(fileName);
                    backedUpCount++;
                }

                // Copy the new source file to target
                File.Copy(sourceFile, targetFile, true);
                _state.TrackedFiles.Add(fileName);
                syncedCount++;
            }

            // Save updated state
            _stateService.SaveState(_state);

            RefreshSourceFiles();
            OnPropertyChanged(nameof(TrackedFileCount));
            StatusMessage = $"Synced {syncedCount} new file(s), {backedUpCount} file(s) backed up. Total tracked: {_state.TrackedFiles.Count}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error syncing files: {ex.Message}";
            MessageBox.Show($"An error occurred while syncing:\n\n{ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    #endregion

    #region Helper Methods

    private string? BrowseForFolder(string description)
    {
        // Using OpenFolderDialog for WPF (available in .NET 8+)
        var dialog = new OpenFolderDialog
        {
            Title = description,
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
        {
            return dialog.FolderName;
        }

        return null;
    }

    private void LoadState()
    {
        try
        {
            _state = _stateService.LoadState();
            TargetPath = _state.TargetPath;
            SourcePath = _state.SourcePath;
            IsSwapActive = _state.IsSwapActive;

            if (IsSwapActive)
            {
                StatusMessage = "Swap is currently active. Turn OFF to modify paths.";
            }
            else if (!string.IsNullOrEmpty(TargetPath) && !string.IsNullOrEmpty(SourcePath))
            {
                StatusMessage = "Paths loaded from previous session.";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to load state: {ex.Message}";
        }
    }

    private void SaveCurrentPaths()
    {
        try
        {
            _state.TargetPath = TargetPath;
            _state.SourcePath = SourcePath;
            _stateService.SaveState(_state);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to save paths: {ex.Message}";
        }
    }

    private void RefreshSourceFiles()
    {
        try
        {
            var files = new ObservableCollection<SourceFileEntry>();
            var folders = new ObservableCollection<SourceFolder>();

            if (!string.IsNullOrEmpty(SourcePath) && Directory.Exists(SourcePath))
            {
                // Create root folder
                var rootFolder = new SourceFolder
                {
                    Name = "(Root)",
                    FullPath = SourcePath,
                    RelativePath = "(Root)",
                    IsExpanded = true
                };

                // Get all subdirectories
                var directories = Directory.GetDirectories(SourcePath, "*", SearchOption.AllDirectories);
                var folderDict = new Dictionary<string, SourceFolder>
                {
                    { "(Root)", rootFolder }
                };

                foreach (var dir in directories)
                {
                    var relativePath = Path.GetRelativePath(SourcePath, dir);
                    var folder = new SourceFolder
                    {
                        Name = Path.GetFileName(dir),
                        FullPath = dir,
                        RelativePath = relativePath,
                        IsExpanded = true
                    };
                    folderDict[relativePath] = folder;
                    folders.Add(folder);
                }

                // Add root folder at the beginning
                folders.Insert(0, rootFolder);

                // Get all files and assign to folders
                var allFiles = Directory.GetFiles(SourcePath, "*", SearchOption.AllDirectories);
                
                foreach (var filePath in allFiles)
                {
                    var fileInfo = new FileInfo(filePath);
                    var relativePath = Path.GetRelativePath(SourcePath, filePath);
                    var folderPath = Path.GetDirectoryName(relativePath) ?? string.Empty;
                    
                    // Use "(Root)" for files in the root folder
                    if (string.IsNullOrEmpty(folderPath))
                    {
                        folderPath = "(Root)";
                    }

                    var fileEntry = new SourceFileEntry
                    {
                        FileName = fileInfo.Name,
                        FolderPath = folderPath,
                        RelativePath = relativePath,
                        FullPath = filePath,
                        FileSize = fileInfo.Length,
                        Extension = fileInfo.Extension,
                        LastModified = fileInfo.LastWriteTime
                    };

                    files.Add(fileEntry);

                    // Add file to corresponding folder
                    if (folderDict.TryGetValue(folderPath, out var folder))
                    {
                        folder.Files.Add(fileEntry);
                    }
                }

                // Check for duplicate filenames
                DuplicateFiles = _fileSwapService.FindDuplicateFilenames(SourcePath);
                HasDuplicates = DuplicateFiles.Count > 0;

                if (HasDuplicates)
                {
                    StatusMessage = $"⚠️ Found {files.Count} file(s) with {DuplicateFiles.Count} duplicate filename(s). Resolve duplicates before swapping.";
                }
                else
                {
                    StatusMessage = $"Found {files.Count} file(s) in {folders.Count} folder(s).";
                }
            }
            else
            {
                StatusMessage = "Source path is empty or does not exist.";
                DuplicateFiles = new Dictionary<string, List<string>>();
                HasDuplicates = false;
            }

            SourceFiles = files;
            SourceFolders = folders;
            OnPropertyChanged(nameof(TotalFileCount));
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading files: {ex.Message}";
            SourceFiles = new ObservableCollection<SourceFileEntry>();
            SourceFolders = new ObservableCollection<SourceFolder>();
            DuplicateFiles = new Dictionary<string, List<string>>();
            HasDuplicates = false;
        }
    }

    #region Folder Management

    private bool CanCreateFolder()
    {
        return !IsSwapActive && 
               !string.IsNullOrEmpty(SourcePath) && 
               Directory.Exists(SourcePath) &&
               !string.IsNullOrWhiteSpace(NewFolderName);
    }

    private void CreateFolder()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(NewFolderName))
            {
                StatusMessage = "Please enter a folder name.";
                return;
            }

            // Sanitize folder name
            var invalidChars = Path.GetInvalidFileNameChars();
            var sanitizedName = string.Join("_", NewFolderName.Split(invalidChars));

            var newFolderPath = Path.Combine(SourcePath, sanitizedName);

            if (Directory.Exists(newFolderPath))
            {
                StatusMessage = $"Folder '{sanitizedName}' already exists.";
                return;
            }

            Directory.CreateDirectory(newFolderPath);
            NewFolderName = string.Empty;
            RefreshSourceFiles();
            StatusMessage = $"Folder '{sanitizedName}' created successfully.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error creating folder: {ex.Message}";
        }
    }

    private bool CanDeleteFolder()
    {
        return !IsSwapActive && 
               SelectedFolder != null && 
               !SelectedFolder.IsRoot;
    }

    private void DeleteFolder()
    {
        try
        {
            if (SelectedFolder == null || SelectedFolder.IsRoot)
            {
                StatusMessage = "Cannot delete root folder.";
                return;
            }

            var result = MessageBox.Show(
                $"Are you sure you want to delete the folder '{SelectedFolder.Name}' and all its contents?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            if (Directory.Exists(SelectedFolder.FullPath))
            {
                Directory.Delete(SelectedFolder.FullPath, true);
            }

            RefreshSourceFiles();
            StatusMessage = $"Folder '{SelectedFolder.Name}' deleted successfully.";
            SelectedFolder = null;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error deleting folder: {ex.Message}";
        }
    }

    public void MoveFileToFolder(SourceFileEntry? file, SourceFolder? targetFolder)
    {
        try
        {
            if (IsSwapActive)
            {
                StatusMessage = "Cannot move files while swap is active.";
                return;
            }

            if (file == null || targetFolder == null)
            {
                return;
            }

            // Determine source and destination paths
            var sourceFilePath = file.FullPath;
            var destinationFolder = targetFolder.FullPath;
            var destinationFilePath = Path.Combine(destinationFolder, file.FileName);

            // Check if file already exists at destination
            if (File.Exists(destinationFilePath))
            {
                var result = MessageBox.Show(
                    $"A file named '{file.FileName}' already exists in '{targetFolder.Name}'. Overwrite?",
                    "File Exists",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                {
                    return;
                }
            }

            // Move the file
            File.Move(sourceFilePath, destinationFilePath, true);
            
            RefreshSourceFiles();
            StatusMessage = $"Moved '{file.FileName}' to '{targetFolder.Name}'.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error moving file: {ex.Message}";
        }
    }

    #endregion

    #endregion

    #region File System Watcher

    private void SetupFileWatcher()
    {
        // Dispose existing watcher
        DisposeFileWatcher();

        if (string.IsNullOrEmpty(SourcePath) || !Directory.Exists(SourcePath))
        {
            return;
        }

        try
        {
            _fileWatcher = new FileSystemWatcher(SourcePath)
            {
                NotifyFilter = NotifyFilters.FileName | 
                               NotifyFilters.DirectoryName | 
                               NotifyFilters.LastWrite |
                               NotifyFilters.Size,
                IncludeSubdirectories = true,
                EnableRaisingEvents = true
            };

            _fileWatcher.Created += OnFileSystemChanged;
            _fileWatcher.Deleted += OnFileSystemChanged;
            _fileWatcher.Renamed += OnFileSystemRenamed;
            _fileWatcher.Changed += OnFileSystemChanged;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to setup file watcher: {ex.Message}";
        }
    }

    private void OnFileSystemChanged(object sender, FileSystemEventArgs e)
    {
        // Refresh on UI thread with debounce
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            RefreshSourceFiles();
        });
    }

    private void OnFileSystemRenamed(object sender, RenamedEventArgs e)
    {
        // Refresh on UI thread
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            RefreshSourceFiles();
        });
    }

    private void DisposeFileWatcher()
    {
        if (_fileWatcher != null)
        {
            _fileWatcher.EnableRaisingEvents = false;
            _fileWatcher.Created -= OnFileSystemChanged;
            _fileWatcher.Deleted -= OnFileSystemChanged;
            _fileWatcher.Renamed -= OnFileSystemRenamed;
            _fileWatcher.Changed -= OnFileSystemChanged;
            _fileWatcher.Dispose();
            _fileWatcher = null;
        }
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_isDisposed)
        {
            if (disposing)
            {
                DisposeFileWatcher();
            }
            _isDisposed = true;
        }
    }

    #endregion

    #region INotifyPropertyChanged

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    #endregion
}

