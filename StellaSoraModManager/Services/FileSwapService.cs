using System.IO;
using StellaSoraModManager.Models;

namespace StellaSoraModManager.Services;

/// <summary>
/// Service for handling file swap operations between folders
/// </summary>
public class FileSwapService
{
    /// <summary>
    /// Finds duplicate filenames in the source folder (files with same name in different subfolders)
    /// </summary>
    /// <param name="sourcePath">The source folder path</param>
    /// <returns>Dictionary of duplicate filenames with their full paths</returns>
    public Dictionary<string, List<string>> FindDuplicateFilenames(string sourcePath)
    {
        var duplicates = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        
        if (string.IsNullOrEmpty(sourcePath) || !Directory.Exists(sourcePath))
        {
            return duplicates;
        }

        var allFiles = Directory.GetFiles(sourcePath, "*", SearchOption.AllDirectories);
        var fileGroups = allFiles
            .GroupBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1);

        foreach (var group in fileGroups)
        {
            duplicates[group.Key] = group.ToList();
        }

        return duplicates;
    }

    /// <summary>
    /// Checks if the source folder has any duplicate filenames
    /// </summary>
    /// <param name="sourcePath">The source folder path</param>
    /// <returns>True if duplicates exist</returns>
    public bool HasDuplicateFilenames(string sourcePath)
    {
        return FindDuplicateFilenames(sourcePath).Count > 0;
    }

    /// <summary>
    /// Activates the swap: backs up target files and copies source files to target
    /// </summary>
    /// <param name="state">The current swap state</param>
    /// <returns>Updated swap state with tracked and backed up files</returns>
    public SwapState ActivateSwap(SwapState state)
    {
        if (string.IsNullOrEmpty(state.TargetPath) || string.IsNullOrEmpty(state.SourcePath))
        {
            throw new InvalidOperationException("Target and source paths must be set before activating swap.");
        }

        if (!Directory.Exists(state.SourcePath))
        {
            throw new DirectoryNotFoundException($"Source path does not exist: {state.SourcePath}");
        }

        if (!Directory.Exists(state.TargetPath))
        {
            throw new DirectoryNotFoundException($"Target path does not exist: {state.TargetPath}");
        }

        // Create backup folder path using source folder name
        var sourceFolderName = Path.GetFileName(state.SourcePath);
        var backupBasePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StellaSoraModManager",
            "Backups",
            sourceFolderName + "_backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss")
        );

        state.BackupPath = backupBasePath;
        state.TrackedFiles = [];
        state.BackedUpFiles = [];

        // Ensure backup directory exists
        Directory.CreateDirectory(backupBasePath);

        // Get all source files and create a lookup by FILENAME only (flattened)
        var modFiles = Directory.GetFiles(state.SourcePath, "*", SearchOption.AllDirectories);
        var sourceFileNames = new HashSet<string>(
            modFiles.Select(f => Path.GetFileName(f)),
            StringComparer.OrdinalIgnoreCase
        );

        // Step 1: Backup only target files that have MATCHING FILENAME in source (flat matching)
        var targetFiles = Directory.GetFiles(state.TargetPath, "*", SearchOption.AllDirectories);
        foreach (var targetFile in targetFiles)
        {
            var fileName = Path.GetFileName(targetFile);
            
            // Only backup if a file with the same FILENAME exists in source
            if (sourceFileNames.Contains(fileName))
            {
                // Use the filename as the backup path (flat structure)
                var backupFile = Path.Combine(backupBasePath, fileName);

                // Move file to backup
                File.Move(targetFile, backupFile, true);
                state.BackedUpFiles.Add(fileName);
            }
        }

        // Step 2: Copy all source files to target (flattened - directly into target folder)
        foreach (var modFile in modFiles)
        {
            var fileName = Path.GetFileName(modFile);
            var targetFile = Path.Combine(state.TargetPath, fileName);

            // Copy file to target (flat structure)
            File.Copy(modFile, targetFile, true);
            state.TrackedFiles.Add(fileName);
        }

        state.IsSwapActive = true;
        return state;
    }

    /// <summary>
    /// Deactivates the swap: deletes tracked files from target and restores backed up files
    /// </summary>
    /// <param name="state">The current swap state</param>
    /// <returns>Updated swap state</returns>
    public SwapState DeactivateSwap(SwapState state)
    {
        if (!state.IsSwapActive)
        {
            throw new InvalidOperationException("Swap is not active.");
        }

        if (string.IsNullOrEmpty(state.BackupPath) || !Directory.Exists(state.BackupPath))
        {
            throw new DirectoryNotFoundException($"Backup path does not exist or is not set: {state.BackupPath}");
        }

        // Step 1: Delete all tracked files from target (flat filenames)
        foreach (var fileName in state.TrackedFiles)
        {
            var targetFile = Path.Combine(state.TargetPath, fileName);
            if (File.Exists(targetFile))
            {
                File.Delete(targetFile);
            }
        }

        // Step 2: Move all backed up files back to target (flat filenames)
        foreach (var fileName in state.BackedUpFiles)
        {
            var backupFile = Path.Combine(state.BackupPath, fileName);
            var targetFile = Path.Combine(state.TargetPath, fileName);

            if (File.Exists(backupFile))
            {

                // Move file back to target
                File.Move(backupFile, targetFile, true);
            }
        }

        // Step 3: Delete the backup folder
        if (Directory.Exists(state.BackupPath))
        {
            Directory.Delete(state.BackupPath, true);
        }

        // Reset state
        state.IsSwapActive = false;
        state.BackupPath = string.Empty;
        state.TrackedFiles.Clear();
        state.BackedUpFiles.Clear();

        return state;
    }

    /// <summary>
    /// Validates that both paths are set and exist
    /// </summary>
    public bool ValidatePaths(string targetPath, string sourcePath)
    {
        return !string.IsNullOrEmpty(targetPath) 
               && !string.IsNullOrEmpty(sourcePath) 
               && Directory.Exists(targetPath) 
               && Directory.Exists(sourcePath);
    }
}

