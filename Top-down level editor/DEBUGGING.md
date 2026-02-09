# Debugging Guide

## Setup Debug Tools

### 1. Create DebugLogger GameObject

In your Unity scene:
1. Create an empty GameObject (Right-click in Hierarchy → Create Empty)
2. Name it "DebugLogger"
3. Add the `DebugLogger` component to it

This will automatically capture ALL Unity console messages to a file.

### 2. Create DiagnosticChecker GameObject

1. Create an empty GameObject (Right-click in Hierarchy → Create Empty)
2. Name it "DiagnosticChecker"
3. Add the `DiagnosticChecker` component to it
4. In Inspector, assign references:
   - **Main Camera**: Drag your camera from Hierarchy
   - **Image Manager**: Drag your ImageManager GameObject
   - **Player Grid**: Drag your PlayerGrid GameObject (if you have one)

### 3. Find the Log File

The log file is created at: **Application.persistentDataPath/debug_log.txt**

On Linux, this is typically:
```
~/.config/unity3d/DefaultCompany/Top-down level editor/debug_log.txt
```

Or check the Console - it will print the full path when the game starts:
```
Debug logging initialized. Log file: /path/to/debug_log.txt
```

## Usage

### Automatic Logging
Once DebugLogger is in your scene, everything logged to the Unity Console is also written to the file.

### Manual Diagnostics
Press **F1** during gameplay to dump detailed diagnostic information:
- Camera position, rotation, settings
- All placed images (position, scale, renderer status, in frustum?)
- Player grid status
- All renderers in scene

### Reading the Log File

You can:
1. Open the file in any text editor
2. Use `tail -f` to watch it live: `tail -f ~/.config/unity3d/DefaultCompany/Top-down\ level\ editor/debug_log.txt`
3. Copy the entire file to share with Claude

## What to Check

### Images Not Visible
Press F1 and look for:
- **Renderer: DISABLED** - renderer was turned off
- **In Camera Frustum: False** - image is outside camera view
- **Has Texture: False** - texture not loaded
- **Active: False** - GameObject is inactive

### Player Grid Issues
Press F1 and check:
- **Visible (isVisible): True/False** - toggle state
- **Renderer: ENABLED/DISABLED** - renderer state
- **Material Color** - should be green (0, 1, 0, 0.6)
- **Grid Color** - should match material color

### Camera Issues
Check the initial diagnostics:
- **Position** - should be around (0, 20, 0)
- **Rotation** - should be around (90, 0, 0) for top-down view
- **Orthographic** - should be True
- **Orthographic Size** - reasonable value (not too small or large)

## Common Issues

### Log File Not Created
- Make sure DebugLogger GameObject exists in scene
- Check Console for "Debug logging initialized" message
- Verify write permissions to the directory

### F1 Not Working
- Make sure DiagnosticChecker GameObject exists and has the component
- Check that the script compiled without errors
- Try clicking on Game view first to ensure it has focus

### Can't Find Log File
Look for this message in Console when you start playing:
```
Debug log file location: /full/path/to/debug_log.txt
```

You can also press F1 and it will print the location again.
