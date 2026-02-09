# Scene Setup Guide for v2.0 Components

This guide explains how to set up all the new v2.0 components in the Unity scene.

## Overview of New Components

v2.0 adds the following new manager and UI components:

- **ProjectTracker** - Manages map and library metadata (stored in PlayerPrefs)
- **LibraryManager** - Coordinates library loading and lazy texture loading
- **StatusBar** - Shows contextual hints and mouse coordinates
- **StartupDialog** - Project hub showing recent maps and management actions
- **HelpDialog** - Shows key bindings and tips (? key)
- **ConfirmationDialog** - Reusable yes/no confirmation dialog
- **InputDialog** - Reusable text input dialog

## Scene Hierarchy Setup

### 1. Managers (Empty GameObjects)

Create these as empty GameObjects at the root of the scene:

#### ProjectTracker
- **GameObject Name**: `ProjectTracker`
- **Component**: `ProjectTracker.cs`
- **Inspector Settings**:
  - Default Library URL: `http://www.badcheese.com/unity/image-library.json` (or your URL)
- **Notes**:
  - Singleton component with DontDestroyOnLoad
  - Initializes on Awake
  - No references needed

#### LibraryManager
- **GameObject Name**: `LibraryManager`
- **Component**: `LibraryManager.cs`
- **Inspector Settings**: None
- **Notes**:
  - Singleton component with DontDestroyOnLoad
  - Auto-loads libraries from ProjectTracker on Start()
  - References are found automatically

### 2. Canvas Components

#### StatusBar
- **GameObject Name**: `StatusBar`
- **Parent**: Attach to existing `Canvas` GameObject
- **Component**: `StatusBar.cs`
- **Inspector Settings**:
  - **Image Manager**: Drag `ImageManager` GameObject here
  - **Image Browser UI**: Drag `ImageBrowserUI_New` GameObject here
  - **Main Camera**: Drag `Main Camera` here (auto-finds if not set)
  - Bar Height: `30` (default)
  - Font Size: `12` (default)
  - Update Interval: `0.1` (default)
- **Notes**:
  - Creates UI at top of screen on Start()
  - Updates hints based on editor state
  - Shows mouse X,Z coordinates

#### StartupDialog
- **GameObject Name**: `StartupDialog`
- **Parent**: Attach to existing `Canvas` GameObject
- **Component**: `StartupDialog.cs`
- **Inspector Settings**:
  - **Server Manager**: Drag `ServerManager` GameObject here
  - **Help Dialog**: Drag `HelpDialog` GameObject here (see below)
  - **Confirmation Dialog**: Drag `ConfirmationDialog` GameObject here (see below)
  - **Input Dialog**: Drag `InputDialog` GameObject here (see below)
  - Dialog Width: `600` (default)
  - Dialog Height: `500` (default)
  - Show On Start: `true` (for now, can disable later)
- **Notes**:
  - Shows project hub with recent maps
  - Creates UI on Awake()
  - Calls ProjectTracker and ServerManager methods

#### HelpDialog
- **GameObject Name**: `HelpDialog`
- **Parent**: Attach to existing `Canvas` GameObject
- **Component**: `HelpDialog.cs`
- **Inspector Settings**:
  - Help Key: `Question` (default - Shift+/)
  - Dialog Width: `700` (default)
  - Dialog Height: `600` (default)
- **Notes**:
  - Triggered by ? key (Shift+/)
  - Creates scrollable help UI on Start()
  - Also closeable with Escape

#### ConfirmationDialog
- **GameObject Name**: `ConfirmationDialog`
- **Parent**: Attach to existing `Canvas` GameObject
- **Component**: `ConfirmationDialog.cs`
- **Inspector Settings**:
  - Dialog Width: `400` (default)
  - Dialog Height: `200` (default)
- **Notes**:
  - Reusable component for yes/no confirmations
  - Used by StartupDialog for delete confirmations
  - Call `Show(title, message, callback)` to use

#### InputDialog
- **GameObject Name**: `InputDialog`
- **Parent**: Attach to existing `Canvas` GameObject
- **Component**: `InputDialog.cs`
- **Inspector Settings**:
  - Dialog Width: `450` (default)
  - Dialog Height: `220` (default)
- **Notes**:
  - Reusable component for text input
  - Used by StartupDialog for "Add by ID"
  - Call `Show(title, message, placeholder, default, callback)` to use

### 3. Updated Existing Components

#### ImageBrowserUI_New
- **New Field**: `Library Manager` - Drag `LibraryManager` GameObject here
- **Notes**:
  - Now uses LibraryManager for library data
  - Supports lazy loading when folders expanded
  - Shows remove button on library folders

#### ImageLibraryLoader
- **New Field**: `Library Manager` - Drag `LibraryManager` GameObject here
- **Removed Field**: `Test Library Url` (no longer used)
- **Removed Field**: `Load From Url Key` (U key removed)
- **Notes**:
  - U key functionality removed
  - Now delegates to LibraryManager for loading
  - Keep for backward compatibility with test libraries

#### ImageManager
- **No Changes**: Works as-is
- **New Method**: `HasSelection()` - Used by StatusBar

## Complete Scene Hierarchy Example

```
Scene: SampleScene
├── Main Camera
│   └── CameraController
├── GridBackground
│   └── GridRenderer
├── PlayerGrid
│   └── PlayerGrid
├── ImageManager (empty GameObject)
│   └── ImageManager
├── MapManager (empty GameObject)
│   └── MapManager
├── ServerManager (empty GameObject)
│   └── ServerManager
├── MapIdManager (empty GameObject)
│   └── MapIdManager
├── EditorModeManager (empty GameObject)
│   └── EditorModeManager
├── ProjectTracker (empty GameObject) [NEW]
│   └── ProjectTracker
├── LibraryManager (empty GameObject) [NEW]
│   └── LibraryManager
├── ImageLibraryLoader (empty GameObject)
│   └── ImageLibraryLoader
├── Canvas
│   ├── ImageBrowserUI_New
│   │   └── ImageBrowserUI_New
│   ├── SaveMapDialog
│   │   └── SaveMapDialog
│   ├── LoadMapDialog
│   │   └── LoadMapDialog
│   ├── MapIdDialog
│   │   └── MapIdDialog
│   ├── TextLabelManager
│   │   └── TextLabelManager
│   ├── StatusBar [NEW]
│   │   └── StatusBar
│   ├── StartupDialog [NEW]
│   │   └── StartupDialog
│   ├── HelpDialog [NEW]
│   │   └── HelpDialog
│   ├── ConfirmationDialog [NEW]
│   │   └── ConfirmationDialog
│   └── InputDialog [NEW]
│       └── InputDialog
└── DebugLogger (optional)
    └── DebugLogger
```

## Reference Connections Checklist

Use this checklist to ensure all references are properly wired:

### StatusBar References
- [ ] Image Manager → ImageManager GameObject
- [ ] Image Browser UI → ImageBrowserUI_New GameObject
- [ ] Main Camera → Main Camera GameObject

### StartupDialog References
- [ ] Server Manager → ServerManager GameObject
- [ ] Help Dialog → HelpDialog GameObject
- [ ] Confirmation Dialog → ConfirmationDialog GameObject
- [ ] Input Dialog → InputDialog GameObject

### ImageBrowserUI_New References
- [ ] Image Manager → ImageManager GameObject
- [ ] Text Label Manager → TextLabelManager GameObject
- [ ] Library Manager → LibraryManager GameObject (NEW)

### ImageLibraryLoader References
- [ ] Image Browser UI → ImageBrowserUI_New GameObject
- [ ] Library Manager → LibraryManager GameObject (NEW)

### ImageManager References
- [ ] Main Camera → Main Camera GameObject
- [ ] Text Label Manager → TextLabelManager GameObject
- [ ] Save Map Dialog → SaveMapDialog GameObject
- [ ] Load Map Dialog → LoadMapDialog GameObject

### ServerManager References
- [ ] Map Manager → MapManager GameObject
- [ ] Map Id Manager → MapIdManager GameObject
- [ ] Save Map Dialog → SaveMapDialog GameObject
- [ ] Load Map Dialog → LoadMapDialog GameObject

## Testing the Setup

After setting up all components, test the following:

### 1. Startup
- [ ] Press Play - StartupDialog should appear
- [ ] Dialog shows "No recent maps" message (on first run)

### 2. Status Bar
- [ ] Status bar visible at top of screen
- [ ] Shows default hints: "WASD: Pan | Wheel: Zoom | B: Browser..."
- [ ] Mouse coordinates update as you move mouse

### 3. Help Dialog
- [ ] Press ? (Shift+/) - Help dialog appears
- [ ] Content is scrollable
- [ ] Press Escape or Close button - Dialog hides

### 4. Image Browser
- [ ] Press B - Browser panel appears
- [ ] Shows "Test Library" folder (from ImageBrowserUI_New)
- [ ] If LibraryManager loaded default library, should see it listed

### 5. Library Management
- [ ] Library folders show progress text (e.g., "Loading... 0/12")
- [ ] Click library folder - Lazy loads textures
- [ ] Progress updates during loading
- [ ] Remove button (red X) visible on library folders

### 6. Map Creation
- [ ] In StartupDialog, click "New Map"
- [ ] Map should be created (check console for IDs)
- [ ] New map should appear in StartupDialog list on next open

## Troubleshooting

### StartupDialog not appearing
- Check `Show On Start` is enabled
- Check `Canvas` has StartupDialog as child
- Check console for errors

### StatusBar not showing hints
- Check `Image Manager` reference is set
- Check `Image Browser UI` reference is set
- Check `Main Camera` reference is set

### Library lazy loading not working
- Check `Library Manager` reference in ImageBrowserUI_New
- Check console for loading errors
- Check library URL is accessible

### Confirmation/Input dialogs not appearing
- Check dialogs are children of Canvas
- Check references in StartupDialog are set
- Check console for initialization errors

## WebGL-Specific Setup

For WebGL builds, ensure:

1. **Project Settings → Player → Publishing Settings**:
   - Allow downloads over HTTP: ✓ Enabled

2. **Plugins Folder**:
   - `Assets/Plugins/WebGL/FileOperations.jslib` exists
   - Unity will automatically include this in WebGL builds

3. **Testing in WebGL**:
   - Export/Import buttons in StartupDialog will use browser file picker
   - Download will trigger browser save dialog
   - Test in actual WebGL build, not Unity Editor

## Next Steps

After scene setup is complete:

1. **Configure Default Library**: Set the URL in ProjectTracker
2. **Test All Features**: Use the testing checklist above
3. **Build and Test WebGL**: Ensure file operations work in browser
4. **Update Documentation**: Document any project-specific changes

## Notes

- All new components are designed to work together
- ProjectTracker and LibraryManager are singletons
- StatusBar, StartupDialog, HelpDialog are UI components
- ConfirmationDialog and InputDialog are reusable utilities
- WebGL file operations require the .jslib plugin
