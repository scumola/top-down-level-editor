# Player Grid Setup Guide

## Quick Setup Instructions

### 1. Create the PlayerGrid GameObject

In your Unity scene:

1. Right-click in the Hierarchy panel
2. Select "Create Empty"
3. Rename it to "PlayerGrid"
4. Make sure its Transform is at position (0, 0, 0)

### 2. Add the PlayerGrid Component

1. Select the PlayerGrid GameObject
2. In the Inspector, click "Add Component"
3. Search for "Player Grid"
4. Click to add the PlayerGrid script

### 3. Add Required Components

The PlayerGrid script requires MeshFilter and MeshRenderer components. These should be added automatically when you add the script. If not:

1. Click "Add Component"
2. Search for "Mesh Filter" and add it
3. Click "Add Component" again
4. Search for "Mesh Renderer" and add it

### 4. Configure Settings (Optional)

In the Inspector, you can adjust:

- **Grid Cell Size**: Size of each cell (default: 1)
- **Line Width**: Thickness of grid lines (default: 0.05)
- **Grid Color**: Color of the lines (default: bright green with 60% alpha)
- **Use Hex Grid**: Unchecked = square grid, Checked = hexagon grid
- **Layer Order**: Initial layer height (default: 1000, very high)

### 5. Assign Reference (Optional)

The PlayerGrid will automatically find the ImageManager, but you can manually assign it:

1. Find the "Image Manager" field in the Inspector
2. Drag your ImageManager GameObject from the Hierarchy into this field

### 6. Test the Grid

Press Play in Unity Editor:

1. Press **G** to toggle the grid on/off
2. Press **H** to switch between square and hexagon patterns (only works when grid is visible)
3. Press **[** to move the grid down (behind objects)
4. Press **]** to move the grid up (in front of objects)

### 7. Check the Console

Look for these debug messages:
- "PlayerGrid initialized. Press G to toggle visibility."
- "G key pressed, toggling grid visibility (was false/true)"
- "H key pressed, switching to hexagon/square grid"
- "Player grid: visible/hidden"
- "Player grid layer: X (Y: Y.YYY)"

## Troubleshooting

### Grid not visible when toggled on

1. Check Console for error messages
2. Verify the shader compiled correctly (look for "Using Custom/PlayerGridShader" message)
3. Check that the GameObject is at position (0, 0, 0)
4. Try changing the grid color to something very bright and obvious
5. Check that the MeshRenderer component is enabled

### G key not working

1. Check Console to see if "G key pressed" message appears
2. If no message, check that the PlayerGrid component is enabled
3. Verify Active Input Handling is set to "Both" in Project Settings

### Grid appears in wrong location

1. Select the PlayerGrid GameObject in Hierarchy
2. In Inspector, set Transform Position to (0, 0, 0)
3. Set Rotation to (0, 0, 0)
4. Set Scale to (1, 1, 1)

### Shader not compiling

If you see "Custom/PlayerGridShader not found" warning:

1. Check that PlayerGridShader.shader exists in Assets/Shaders/
2. Try reimporting the shader (right-click → Reimport)
3. The grid will use a fallback shader (solid colored plane) if custom shader fails

### H key not switching grid types

1. Make sure the grid is visible first (press G to turn it on)
2. Check Console for "H key pressed" message
3. The hex grid uses a different algorithm - the change may be subtle

## Expected Behavior

- **Initial state**: Grid is hidden
- **Press G once**: Grid appears as bright green lines on transparent background
- **Grid location**: Should be centered at world origin (0, 0, 0), covering the same area as the background grid
- **Default layer**: Very high (1000) so it appears on top of all images
- **Lowering layer**: Press [ multiple times to move grid behind trees/buildings
- **Color**: Bright green (adjustable in Inspector) for visibility on sand background
