namespace StellaSoraModManager.Models;

/// <summary>
/// Represents the state of a file swap operation
/// </summary>
public class SwapState
{
    /// <summary>
    /// The target path where files will be swapped to
    /// </summary>
    public string TargetPath { get; set; } = string.Empty;

    /// <summary>
    /// The source path where mod files are located
    /// </summary>
    public string SourcePath { get; set; } = string.Empty;

    /// <summary>
    /// The backup path where original files are stored
    /// </summary>
    public string BackupPath { get; set; } = string.Empty;

    /// <summary>
    /// Whether the swap is currently active (on/off state)
    /// </summary>
    public bool IsSwapActive { get; set; }

    /// <summary>
    /// List of files that were copied from source to target (tracked for deletion when turning off)
    /// </summary>
    public List<string> TrackedFiles { get; set; } = new();

    /// <summary>
    /// List of files that were backed up from target (tracked for restoration when turning off)
    /// </summary>
    public List<string> BackedUpFiles { get; set; } = new();
}

