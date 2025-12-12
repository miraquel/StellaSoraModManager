using System.IO;
using System.Text.Json;
using StellaSoraModManager.Models;

namespace StellaSoraModManager.Services;

/// <summary>
/// Service for persisting and loading swap state to/from a JSON file
/// </summary>
public class StateService
{
    private readonly string _stateFilePath;

    public StateService()
    {
        // Store state in the application's local data folder
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var appFolder = Path.Combine(appDataPath, "StellaSoraModManager");
        
        // Ensure the directory exists
        if (!Directory.Exists(appFolder))
        {
            Directory.CreateDirectory(appFolder);
        }

        _stateFilePath = Path.Combine(appFolder, "swap_state.json");
    }

    /// <summary>
    /// Saves the swap state to a JSON file
    /// </summary>
    public void SaveState(SwapState state)
    {
        try
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };
            var json = JsonSerializer.Serialize(state, options);
            File.WriteAllText(_stateFilePath, json);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to save state: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Loads the swap state from a JSON file
    /// </summary>
    public SwapState LoadState()
    {
        try
        {
            if (!File.Exists(_stateFilePath))
            {
                return new SwapState();
            }

            var json = File.ReadAllText(_stateFilePath);
            var state = JsonSerializer.Deserialize<SwapState>(json);
            return state ?? new SwapState();
        }
        catch (Exception)
        {
            // If loading fails, return a fresh state
            return new SwapState();
        }
    }

    /// <summary>
    /// Checks if a saved state exists
    /// </summary>
    public bool StateExists()
    {
        return File.Exists(_stateFilePath);
    }

    /// <summary>
    /// Deletes the saved state file
    /// </summary>
    public void DeleteState()
    {
        if (File.Exists(_stateFilePath))
        {
            File.Delete(_stateFilePath);
        }
    }
}

