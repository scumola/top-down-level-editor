# D&D Tabletop Map Display Tool

## Project Overview

This is a free, web-based D&D tabletop map display tool built in Unity that exports to WebGL. It's designed for D&D tables with large HDTVs built into the tabletop, allowing dungeon masters to create and display dynamic maps with PNG images.

### Key Features

- **Top-down orthographic camera** with smooth scrolling (WASD, mouse, touch)
- **Two modes**: Editor mode (DM creates/edits maps) and Player mode (read-only viewing)
- **Image browser** with library system supporting web URLs and local files
- **Image manipulation**: place, drag, scale, rotate, duplicate, layer ordering, and delete
- **Direct click-and-drag**: Click any image to select and drag immediately (no pre-selection needed)
- **Player grid overlay**: Square or hexagon grid with texture-based rendering for WebGL compatibility
- **Random variations**: Images placed with random rotation (0-360°) and ±10% scale variation
- **Performance optimization**: Automatic frustum culling for off-screen images (currently disabled for testing)
- **Save/Load maps** as JSON files (local storage with future server support planned)

---

## Unity Setup Requirements

### Unity Version
**Unity 6000.2.10f1** (Unity 6)

### Required Packages
- Universal Render Pipeline (URP) 17.2.0
- Input System 1.14.2
- AI Navigation 2.0.9
- Visual Scripting 1.9.9
- Timeline 1.8.9

### Project Settings
- **Platform**: WebGL (for web deployment) / Standalone (for development)
- **Active Input Handling**: Both (Input Manager + Input System)
  - Location: Edit → Project Settings → Player → Other Settings → Active Input Handling
- **Allow Downloads Over HTTP**: Yes (for loading images from URLs)
  - Location: Edit → Project Settings → Player → Publishing Settings → Allow downloads over HTTP

### Graphics Settings
- **Render Pipeline**: Universal Render Pipeline (URP)
- **Color Space**: Linear (recommended)

---

## Project Structure

```
Assets/
├── Scenes/
│   └── SampleScene.unity         # Main scene
├── scripts/                      # All C# scripts
│   ├── CameraController.cs       # Camera movement and zoom
│   ├── GridRenderer.cs           # Background grid
│   ├── PlacedImage.cs            # Individual placed images
│   ├── ImageManager.cs           # Image placement and manipulation
│   ├── ImageBrowserUI.cs         # Bottom panel UI
│   ├── ImageLibrary.cs           # Library data structures
│   ├── ImageLibraryLoader.cs     # URL/file loading
│   ├── MapData.cs                # Save/load serialization
│   ├── MapManager.cs             # Save/load management
│   ├── EditorModeManager.cs      # Mode switching
│   ├── PlayerGrid.cs             # Player grid overlay
│   └── FrustumCuller.cs          # Performance optimization
├── Shaders/
│   ├── GridShader.shader         # Background grid shader
│   └── PlayerGridShader.shader   # Player grid overlay shader
├── Settings/                     # URP configuration
├── objects/                      # Game objects
└── images/                       # Image assets
```

---

## Complete Control Scheme

### Camera Controls
- **WASD**: Pan camera
- **Middle Mouse Button + Drag**: Pan camera
- **Mouse Wheel**: Zoom in/out
- **Touch Drag** (mobile): Pan camera
- **Pinch** (mobile): Zoom in/out

### Mode Controls
- **Tab**: Toggle between Editor and Player mode

### Image Manipulation (Editor Mode Only)
- **Space**: Place test image (if test texture assigned)
- **B**: Toggle image browser panel
- **Left Click**: Select image or place image (when in placement mode)
- **Left Click + Drag**: Move image (auto-selects on click, no pre-selection needed)
- **Right Click / Escape**: Cancel image placement
- **+/= or Numpad +**: Increase selected image scale
- **- or Numpad -**: Decrease selected image scale
- **Q**: Rotate selected image left (counterclockwise)
- **E**: Rotate selected image right (clockwise)
- **Page Up**: Increase selected image layer (move up)
- **Page Down**: Decrease selected image layer (move down)
- **C**: Clone/duplicate selected image (with random rotation and ±10% scale variation)
- **Delete / Backspace**: Delete selected image

### Player Grid Controls (Any Mode)
- **G**: Toggle player grid visibility
- **H**: Switch between square and hexagon grid
- **[ (Left Bracket)**: Decrease grid layer (move grid down, behind objects)
- **] (Right Bracket)**: Increase grid layer (move grid up, in front of objects)

### Save/Load (Editor Mode Only)
- **Ctrl+S**: Save current map to JSON file
- **Ctrl+L**: Load map from JSON file

### Library Loading
- **U**: Load library from hardcoded URL (development feature)

---

## Script Reference

### CameraController.cs
**Purpose**: Manages camera movement, zoom, and input handling

**Key Settings**:
- `keyboardPanSpeed`: Speed of WASD panning (default: 10)
- `mousePanSpeed`: Speed of mouse drag panning (default: 0.5)
- `zoomSpeed`: Speed of zoom (default: 2)
- `minZoom` / `maxZoom`: Zoom limits (default: 5-30)

**Important**: Camera should be set to Orthographic projection and positioned at Y=20 looking down (rotation: 90, 0, 0)

---

### GridRenderer.cs
**Purpose**: Renders the sand-colored background with dark brown grid lines

**Key Settings**:
- `gridCellSize`: Size of each grid cell (default: 1)
- `gridLineColor`: Dark brown lines (0.3, 0.2, 0.1, 0.5)
- `backgroundColor`: Sand/tan color (0.76, 0.7, 0.5)
- `lineWidth`: Width of grid lines (default: 0.02)
- `planeSize`: Size of background plane (default: 1000)

**WebGL Note**: Custom grid shader doesn't work in WebGL, falls back to solid color background

---

### PlacedImage.cs
**Purpose**: Component for individual placed images on the map

**Features**:
- Automatic aspect ratio preservation
- PNG transparency support (requires Unlit/Transparent shader)
- Layer ordering with visual feedback
- Selection highlighting (yellow tint)

**Key Settings**:
- `imageTexture`: The texture to display
- `imagePath`: Source path/URL
- `layerOrder`: Render order (higher = on top)
- `defaultLayer`: Starting layer

**Important**: Y position = 0.5 + (layerOrder × 0.001), Render queue = 3000 + layerOrder

---

### ImageManager.cs
**Purpose**: Main manager for all image placement and manipulation

**Key Features**:
- Places images with random rotation (0-360°) for visual variety
- Applies ±10% random scale variation on placement
- Direct click-and-drag (no pre-selection needed)
- Validates defaultScale to prevent zero-scale bug
- Duplicate functionality with C key (changed from D to avoid WASD conflict)
- Delete functionality with Delete/Backspace
- FrustumCuller currently disabled for testing

**Public Methods**:
- `PlaceImage(texture, path, position, defaultLayer, defaultScale)`: Place new image
- `DuplicateImage(image)`: Create duplicate with random rotation and ±10% scale variation
- `DeleteImage(image)`: Remove image from map
- `GetPlacedImages()`: Get list of all images
- `ClearAllImages()`: Remove all images
- `DeselectAll()`: Deselect currently selected image

---

### ImageBrowserUI.cs
**Purpose**: Bottom panel showing library thumbnails

**Key Features**:
- Horizontal scrolling thumbnail view
- Click to start placement mode
- Preview with semi-transparent overlay
- Left click to place, right click/escape to cancel
- Only works in Editor mode

**Key Settings**:
- `toggleKey`: Key to show/hide panel (default: B)
- `panelHeight`: Height in pixels (default: 250)
- `thumbnailSize`: Max thumbnail dimension (default: 150)
- `thumbnailSpacing`: Space between thumbnails (default: 15)

**Important**: Thumbnails have `maskable = false` to ensure visibility

---

### ImageLibrary.cs
**Purpose**: Data structures for image library manifests

**Classes**:
- `LibraryImage`: Single image with name, url, defaultLayer, defaultScale, texture
- `ImageLibrary`: Collection of images with title, author, description

**JSON Format**:
```json
{
    "title": "Fantasy Library",
    "author": "John Doe",
    "description": "A collection of fantasy map assets",
    "images": [
        {
            "name": "Tree",
            "url": "http://example.com/tree.png",
            "defaultLayer": 5,
            "defaultScale": 1.2
        },
        {
            "name": "Road",
            "url": "http://example.com/road.png",
            "defaultLayer": 0,
            "defaultScale": 1.0
        }
    ]
}
```

---

### ImageLibraryLoader.cs
**Purpose**: Loads libraries from JSON and downloads textures from URLs

**Key Features**:
- Press U to load from hardcoded URL
- Coroutine-based async downloading
- CORS support required for cross-origin requests
- Duplicate detection by library title

**CORS Setup** (Apache .htaccess):
```apache
Header set Access-Control-Allow-Origin "*"
Header set Access-Control-Allow-Methods "GET, POST, OPTIONS"
Header set Access-Control-Allow-Headers "Content-Type"
```

---

### MapManager.cs
**Purpose**: Save and load map functionality

**Key Features**:
- Ctrl+S saves to `Application.persistentDataPath/mapName.json`
- Ctrl+L loads from file browser
- Serializes position, rotation, scale, layer order
- Texture caching for duplicate images

**Map JSON Format**:
```json
{
    "mapName": "My Map",
    "imageData": [
        {
            "texturePath": "http://example.com/tree.png",
            "position": {"x": 0, "y": 0.5, "z": 0},
            "rotation": {"x": 0, "y": 45, "z": 0},
            "scale": {"x": 1.5, "y": 1.5, "z": 1.5},
            "layerOrder": 5
        }
    ]
}
```

---

### EditorModeManager.cs
**Purpose**: Toggle between Editor and Player mode

**Key Features**:
- Tab key switches modes
- Shows mode indicator in top-right corner
- Green "EDITOR MODE" or blue "PLAYER MODE"
- Disables editor controls in Player mode

---

### PlayerGrid.cs
**Purpose**: Manages player movement grid overlay

**Key Features**:
- Square or hexagon grid patterns (texture-based for WebGL compatibility)
- Semi-transparent with visible grid lines on any background
- Layer ordering with [ and ] keys (starts at layer 0, same as ground)
- Toggle on/off with G key
- Switch grid type with H key
- Works in both Editor and Player modes

**Key Settings**:
- `gridCellSize`: Size of grid cells (default: 1.0)
- `lineWidth`: Width of grid lines (default: 0.05)
- `gridColor`: Color of lines (default: bright green with 0.6 alpha)
- `useHexGrid`: False = square, True = hexagon
- `layerOrder`: Initial layer (default: 0)
- `layerIncrement`: Amount to change layer with [ and ] keys (default: 10)

**Important**: Uses GridTextureGenerator for procedural texture generation. Position must be at (0, 0, 0).

---

### GridTextureGenerator.cs
**Purpose**: Static utility class that generates procedural grid textures for PlayerGrid

**Key Features**:
- Creates square and hexagon grid textures programmatically
- Texture-based approach for WebGL compatibility
- Pointy-top hexagon orientation
- Uses Bresenham's line algorithm for drawing

**Key Methods**:
- `CreateSquareGridTexture(cellSize, lineThickness, lineColor, bgColor)`: Square grid
- `CreateHexGridTexture(cellSize, lineThickness, lineColor, bgColor)`: Hexagon grid
- `DrawPointyTopHex(texture, centerX, centerY, radius, thickness, color)`: Single hexagon
- `DrawThickLine(texture, start, end, thickness, color)`: Line drawing

**Why This Exists**: Shader-based hex grid rendering failed repeatedly (wrong orientation, gaps, quadrant issues). Texture-based approach is more reliable and works better in WebGL.

---

### FrustumCuller.cs
**Purpose**: Performance optimization - disables off-screen renderers

**Key Features**:
- Automatically added to all placed images (currently disabled for testing)
- Checks visibility at intervals (0.1s) not every frame
- Uses camera frustum planes for accurate culling
- Culling margin prevents edge popping

**Key Settings**:
- `targetCamera`: Camera to check against
- `checkInterval`: How often to check (default: 0.1s)
- `cullingMargin`: Extra margin around bounds (default: 2)

**Current Status**: Disabled (commented out in ImageManager) for testing. Will be re-enabled after features stabilized.

---

## Texture Import Settings

For best results, configure texture import settings in Unity:

1. Select the texture in Project window
2. In Inspector:
   - **Texture Type**: Default
   - **Non-Power of Two**: None (preserves aspect ratio)
   - **Alpha Is Transparency**: ✓ (for PNG transparency)
   - **Max Size**: 2048 or 4096 (depending on image quality needs)
   - **Compression**: None (or default for web)
   - **Filter Mode**: Bilinear or Trilinear

---

## Setup Instructions for New Computer

### 1. Install Unity
- Download Unity Hub
- Install Unity 6000.2.10f1
- Include WebGL Build Support module

### 2. Clone/Copy Project
- Copy entire project folder
- Open in Unity Hub → Open → Select project folder

### 3. Open Project
- Unity will import all assets (may take several minutes)
- Check for any missing package errors in Console

### 4. Verify Settings
- Check Project Settings → Player → Other Settings:
  - Active Input Handling = Both
  - Allow downloads over HTTP = Yes
- Check that URP is enabled (Project Settings → Graphics)

### 5. Test in Editor
- Open SampleScene
- Press Play
- Test camera controls (WASD, mouse wheel)
- Test image placement (Space for test image)
- Test player grid (G key)

### 6. Build for WebGL
- File → Build Settings
- Select WebGL platform
- Click "Switch Platform" if needed
- Click "Build" or "Build And Run"
- Choose output folder
- Wait for build (can take 10-30 minutes)

---

## WebGL Deployment

### Known WebGL Limitations

1. **Custom Shaders**: GridShader and PlayerGridShader may not work in WebGL
   - Background falls back to solid sand color
   - Player grid uses simpler rendering or fallback shader

2. **Shader Fallbacks**:
   - PlacedImage tries multiple shaders: Unlit/Transparent → UI/Default → Sprites/Default → Legacy → Mobile
   - Usually UI/Default works in WebGL

3. **File Loading**: Browser file dialogs work differently
   - Save/Load uses browser download/upload
   - Files save to browser's download folder

4. **CORS Required**: Loading images from URLs requires CORS headers on the server

### Hosting WebGL Build

1. Upload Build folder contents to web server
2. Ensure proper MIME types:
   - `.wasm` → application/wasm
   - `.data` → application/octet-stream
   - `.js` → application/javascript
3. Enable CORS if loading external images
4. Test in multiple browsers (Chrome, Firefox, Safari)

---

## Common Issues and Solutions

### Issue: Images appear black where transparency should be
**Solution**:
- Select texture in Project
- Enable "Alpha Is Transparency"
- Set Non-Power of Two to "None"

### Issue: Images appear squished/stretched
**Solution**:
- Set texture Non-Power of Two to "None"
- Increase Max Size to 2048 or 4096

### Issue: Thumbnails not visible in browser panel
**Solution**: Already fixed - images have `maskable = false`

### Issue: Grid appears pink/purple in WebGL
**Solution**: Already fixed - uses solid color fallback

### Issue: U key doesn't load library (CORS error)
**Solution**:
- Add CORS headers to web server
- Clear browser cache
- Test with browser developer console open

### Issue: Controls don't work
**Solution**:
- Check Input Handling set to "Both"
- Make sure Unity Input System package is installed
- Check Console for errors

### Issue: Player grid not visible
**Solution**:
- Press G to toggle it on
- Check that PlayerGrid GameObject is active and at position (0, 0, 0)
- Try adjusting layer with [ or ] keys
- Check grid color has sufficient alpha

### Issue: Images disappear when placed (scale = 0)
**Solution**:
- Add `"defaultScale": 1.0` to all images in library JSON
- Code now validates and fixes this automatically

### Issue: Clone doesn't honor original scale
**Solution**: Fixed - clone now uses original's actual scale as base, then adds random variation

### Issue: D key duplicates while trying to move with WASD
**Solution**: Duplicate key changed to C (for Clone)

---

## Future Enhancements

### Planned Features
1. **Server Backend**: PHP/MySQL for map storage
2. **Unique Map Codes**: Editor code vs Player code
3. **Multi-user Sync**: Synchronized scrolling for multiple viewers
4. **Mobile Touch**: Better touch controls for tablets
5. **Fog of War**: DM-controlled visibility areas
6. **Token System**: Player character tokens with movement
7. **Measurements**: Distance measurement tool
8. **Drawing Tools**: Temporary marks/shapes on map
9. **Animation**: Simple image animations (flickering torches, etc.)
10. **Sound**: Ambient sounds triggered by location

### Deferred Until Server Backend
- Map sharing between users
- Cloud storage of maps
- User accounts and authentication
- Collaborative editing

---

## Development Notes

### Coordinate System
- Unity uses Y-up, right-handed coordinates
- Camera looks down from Y=20 with rotation (90, 0, 0)
- Grid at Y=-1 (below everything)
- Images at Y = 0.5 + (layerOrder × 0.001)
- Player grid at Y = 0.5 + (layerOrder × 0.001), starts at layer 1000

### Layer vs Render Queue
- Both "layerOrder" and render queue used together
- layerOrder determines Y position (prevents Z-fighting)
- Render queue (3000 + layerOrder) determines draw order
- Player grid starts at queue 4000+ to be on top

### Performance Considerations
- FrustumCuller automatically disables off-screen images
- Large maps (1000+ images) should run smoothly
- Consider texture compression for web deployment
- Mipmaps can help with zoom levels

### Code Style
- C# PascalCase for public members
- camelCase for private fields
- XML doc comments on all public methods
- [Tooltip] attributes for Inspector fields

---

## Credits

**Project**: D&D Tabletop Map Display Tool
**Engine**: Unity 6000.2.10f1
**Render Pipeline**: Universal Render Pipeline (URP)
**Target Platform**: WebGL (browser-based)
**License**: Free and open for D&D community use

---

## Support

For issues, questions, or contributions, please refer to:
- Unity Documentation: https://docs.unity3d.com/
- URP Documentation: https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@latest
- This README and inline code comments

---

**Last Updated**: 2025-11-13
**Version**: 1.1 (Recent Updates: texture-based grids, random variations, C key for clone)
