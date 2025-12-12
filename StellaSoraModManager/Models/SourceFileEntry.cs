namespace StellaSoraModManager.Models;

/// <summary>
/// Represents a file entry from the source folder for display in the file list
/// </summary>
public class SourceFileEntry
{
    /// <summary>
    /// The name of the file without path
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// The folder path relative to the source root
    /// </summary>
    public string FolderPath { get; set; } = string.Empty;

    /// <summary>
    /// The full relative path from the source root
    /// </summary>
    public string RelativePath { get; set; } = string.Empty;

    /// <summary>
    /// The full absolute path to the file
    /// </summary>
    public string FullPath { get; set; } = string.Empty;

    /// <summary>
    /// The file size in bytes
    /// </summary>
    public long FileSize { get; set; }

    /// <summary>
    /// The file size formatted as a human-readable string
    /// </summary>
    public string FileSizeFormatted => FormatFileSize(FileSize);

    /// <summary>
    /// The file extension
    /// </summary>
    public string Extension { get; set; } = string.Empty;

    /// <summary>
    /// The last modified date of the file
    /// </summary>
    public DateTime LastModified { get; set; }

    private static string FormatFileSize(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB", "TB"];
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}

