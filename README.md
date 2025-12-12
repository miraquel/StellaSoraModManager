# Stella Sora Mod Manager

A WPF application for swapping files between folders with state tracking and real-time file monitoring.

## Features

- **File Swap**: Swap files between source and target folders with automatic backup
- **State Persistence**: Remember swap state across app restarts
- **Real-time Monitoring**: Watch source folder for changes automatically
- **Incremental Sync**: Sync newly added files after initial activation
- **Folder Management**: Create and delete folders within the source directory
- **Drag & Drop**: Move files between folders via drag and drop
- **Duplicate Detection**: Warns about duplicate filenames before swapping

## How to Use

1. **Select Target Path**: Choose the folder where mod files will be placed (e.g., game folder)
2. **Select Source Path**: Choose the folder containing your mod files
3. **Turn ON**: Activates the swap - backs up matching target files and copies source files
4. **Sync**: Copy any new files added to source folder after activation
5. **Turn OFF**: Restores original files and removes mod files

## Build Instructions

### Prerequisites

- .NET 8.0 SDK or later
- Windows 10/11

### Debug Build

```powershell
dotnet build
```

### Release Build

```powershell
dotnet build -c Release
```

### Publish (Self-Contained Single File)

```powershell
dotnet publish -c Release -p:PublishProfile=FolderProfile
```

Output will be in: `bin\Publish\StellaSoraModManager.exe`

### Publish (Framework-Dependent Portable)

```powershell
dotnet publish -c Release -p:PublishProfile=PortableProfile
```

Output will be in: `bin\Publish-Portable\StellaSoraModManager.exe`

## File Structure

```
StellaSoraModManager/
├── Models/
│   ├── SwapState.cs         # State persistence model
│   ├── SourceFileEntry.cs   # File entry for display
│   └── SourceFolder.cs      # Folder entry for display
├── Services/
│   ├── FileSwapService.cs   # File swap operations
│   └── StateService.cs      # State persistence
├── ViewModels/
│   ├── MainViewModel.cs     # Main application logic
│   └── RelayCommand.cs      # ICommand implementation
├── MainWindow.xaml          # Main UI
├── MainWindow.xaml.cs       # UI code-behind
├── App.xaml                 # Application resources
└── App.xaml.cs              # Application startup
```

## Data Storage

State is saved to: `%LocalAppData%\StellaSoraModManager\swap_state.json`

Backups are stored in: `%LocalAppData%\StellaSoraModManager\Backups\`

## License

Copyright © 2025 StellaSora. All rights reserved.

