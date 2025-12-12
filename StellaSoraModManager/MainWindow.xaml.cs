using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StellaSoraModManager.Models;
using StellaSoraModManager.ViewModels;

namespace StellaSoraModManager;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow
{
    private Point _dragStartPoint;
    private bool _isDragging;

    public MainWindow()
    {
        InitializeComponent();
    }

    #region Drag and Drop - DataGrid (Source)

    private void FilesDataGrid_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);
        _isDragging = false;
    }

    private void FilesDataGrid_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            _isDragging = false;
            return;
        }

        var currentPosition = e.GetPosition(null);
        var diff = _dragStartPoint - currentPosition;

        // Check if the mouse has moved enough to start a drag
        if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
        {
            if (_isDragging)
                return;

            var dataGrid = sender as DataGrid;
            var selectedFile = dataGrid?.SelectedItem as SourceFileEntry;

            if (selectedFile != null)
            {
                _isDragging = true;

                var dragData = new DataObject("SourceFileEntry", selectedFile);
                DragDrop.DoDragDrop(dataGrid!, dragData, DragDropEffects.Move);

                _isDragging = false;
            }
        }
    }

    #endregion

    #region Drag and Drop - TreeView (Target)

    private void FoldersTreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (DataContext is MainViewModel viewModel && e.NewValue is SourceFolder folder)
        {
            viewModel.SelectedFolder = folder;
        }
    }

    private void FoldersTreeView_DragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent("SourceFileEntry"))
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        e.Effects = DragDropEffects.Move;
        e.Handled = true;
    }

    private void FoldersTreeView_Drop(object sender, DragEventArgs e)
    {
        // This handles drops on the TreeView itself (not on specific items)
        e.Handled = true;
    }

    private void FolderItem_DragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent("SourceFileEntry"))
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        // Visual feedback - highlight the folder
        if (sender is FrameworkElement element)
        {
            element.Opacity = 0.7;
        }

        e.Effects = DragDropEffects.Move;
        e.Handled = true;
    }

    private void FolderItem_Drop(object sender, DragEventArgs e)
    {
        // Reset visual feedback
        if (sender is FrameworkElement element)
        {
            element.Opacity = 1.0;
        }

        if (!e.Data.GetDataPresent("SourceFileEntry"))
        {
            e.Handled = true;
            return;
        }

        var file = e.Data.GetData("SourceFileEntry") as SourceFileEntry;
        var targetFolder = (sender as FrameworkElement)?.Tag as SourceFolder;

        if (file != null && targetFolder != null && DataContext is MainViewModel viewModel)
        {
            // Don't move if dropping to the same folder
            var currentFolderPath = file.FolderPath == "(Root)" ? "" : file.FolderPath;
            var targetFolderPath = targetFolder.RelativePath == "(Root)" ? "" : targetFolder.RelativePath;

            if (currentFolderPath != targetFolderPath)
            {
                viewModel.MoveFileToFolder(file, targetFolder);
            }
        }

        e.Handled = true;
    }

    #endregion
}