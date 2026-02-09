# D&D Map Editor - User Guide (v2.2)

A top-down map editor for D&D games, designed for HDTVs built into tabletops. Create dynamic maps with images, save them to the cloud, and share with your players.

---

## Quick Start (5 Minutes)

### First Time Setup

1. **Start the Editor**
   - Launch the application
   - The **Project Manager** dialog appears on startup
   - Choose to create a new map or load an existing one

2. **Create Your First Map**
   - Click **"Create New Map"** in the Project Manager
   - The editor opens in **Editor Mode** with a blank canvas
   - You're ready to start building!

3. **Load an Image Library**
   - Press **L** to open the library load dialog
   - Enter a library URL (or ask your DM for the default library URL)
   - Click **"Load Library"**
   - Images appear in the browser (press **B** if the browser isn't visible)

4. **Place Images on Your Map**
   - Press **B** to open the image browser (bottom panel)
   - Click on a library folder to expand it (images load on-demand)
   - Click any thumbnail to select it
   - Move your mouse over the map and **left-click** to place the image
   - **Right-click** or **Esc** to cancel placement
   - Place more images to build your scene

5. **Navigate the Map**
   - **WASD** keys to pan around
   - **Mouse wheel** to zoom in/out
   - **Middle mouse button + drag** to pan

6. **Save Your Map to the Cloud**
   - Press **Ctrl+Shift+S** (or **Ctrl+Alt+S**)
   - Enter a map title (first save only)
   - Your map saves automatically
   - **⚠ IMPORTANT**: The first save shows a warning with your **Editor ID** and **Player ID**
   - **Copy and save both IDs somewhere safe!** (text file, password manager, etc.)
   - These IDs are the **ONLY** way to access your map again!

7. **Access Your Map Later**
   - Open the **Project Manager** (appears on startup, or press **P**)
   - Your saved maps appear in the list with titles
   - Click **"Load (Edit)"** to edit, or **"Load (View)"** for read-only
   - Or add maps by ID using **"Add Map by ID"**

---

## Key Bindings Reference

### Camera Controls
| Key/Action | Function |
|------------|----------|
| **W/A/S/D** | Pan camera (up/left/down/right) |
| **Mouse Wheel** | Zoom in/out |
| **Middle Mouse + Drag** | Pan camera |
| **Touch Drag** (mobile) | Pan camera |
| **Pinch** (mobile) | Zoom |

### Editor vs Player Mode
The editor has two modes that are **automatically determined** by which ID you use to load a map:

- **Editor Mode**: Full editing capabilities
  - Activated when you load with **Editor ID** or create a new map
  - Can place, move, scale, rotate, delete images and text labels
  - Can save changes to the server
  - Image browser (B key) and all editing controls available

- **Player Mode**: Read-only viewing (locked)
  - Activated when you load with **Player ID** (the shareable ID)
  - Cannot edit anything - viewing only
  - Camera controls work (WASD, zoom), grid toggle works (G key)
  - Perfect for displaying maps to players during gameplay
  - No way to switch to Editor mode - must reload with Editor ID

**Note**: There is no mode indicator or manual toggle - mode is silently determined by which ID you use!

### Project Manager
| Key | Function |
|-----|----------|
| **P** | Open Project Manager (if implemented) |
| **Ctrl+N** | Create new map on server |
| **Ctrl+Shift+S** | Save current map to server |
| **Ctrl+Shift+L** | Load map from server (shows version list) |
| **Ctrl+I** | Display map IDs (Editor ID & Player ID) |

**Project Manager Features**:
- Shows all your saved maps with titles and last edited dates
- **Add Map by ID**: Enter an Editor ID to add a map to your local project list
- **Load (Edit)**: Load map in Editor Mode (full editing)
- **Load (View)**: Load map in Player Mode (read-only)
- **Update Title**: Rename a map and re-save to server
- **Copy IDs**: Copy Editor/Player IDs to clipboard
- **Delete**: Soft-delete a map from the server (requires confirmation)
- **Import/Export**: Backup your project data (map IDs and library URLs)

### Image Browser (Editor Mode)
| Key | Function |
|-----|----------|
| **B** | Toggle image browser panel on/off |
| **L** | Load custom image library from URL |
| **Click folder** | Expand library (images load on-demand - lazy loading) |
| **Click thumbnail** | Select image for placement |
| **Left Click on map** | Place selected image |
| **Right Click / Esc** | Cancel image placement |
| **X button** (on folder) | Remove library from browser |

**Library Features**:
- **Lazy Loading**: Images only download when you expand a library folder (saves bandwidth)
- **Library Titles**: Each library shows its title from the JSON manifest
- **Progress Display**: Shows loading progress when expanding folders
- **Persistent**: Libraries remember between sessions via ProjectTracker

### Image Manipulation (Editor Mode)
| Key | Function |
|-----|----------|
| **Left Click** | Select an image (pixel-perfect - ignores transparent pixels) |
| **Left Click + Drag** | Move selected image |
| **+ or =** | Increase image scale |
| **- or _** | Decrease image scale |
| **Q** | Rotate image **counter-clockwise** |
| **E** | Rotate image **clockwise** |
| **Page Up** | Move image layer up (in front) |
| **Page Down** | Move image layer down (behind) |
| **C** | Clone/duplicate selected image |
| **Delete / Backspace** | Delete selected image |
| **Esc** | Deselect current image |

**Selection Behavior**:
- Clicking on transparent pixels (alpha < 1%) passes through to the image behind
- When multiple images overlap, automatically selects the topmost (highest layer) non-transparent image
- Makes it easy to select objects precisely, even semi-transparent ones (30% opacity works fine!)
- Direct click-and-drag: No need to pre-select - just click and drag any image

**Automatic Variation**:
- Each placed image gets random rotation (0-360°) for natural variety
- Random scale variation (±10%) adds organic feel
- Cloning (C key) preserves original's scale but adds new random rotation/variation

### Grid Overlay (Both Modes)
| Key | Function |
|-----|----------|
| **G** | Toggle grid visibility on/off |
| **H** | Switch between **square** and **hexagon** grid |
| **[ (Left Bracket)** | Move grid layer down (behind objects) |
| **] (Right Bracket)** | Move grid layer up (in front of objects) |

**Grid Features**:
- Two grid types: square or hexagon (pointy-top orientation)
- Texture-based rendering (WebGL compatible)
- Adjustable layer ordering (starts at layer 0)
- Semi-transparent bright green overlay for player movement

### Text Labels (Editor Mode)
| Key | Function |
|-----|----------|
| **T** | Place text label at mouse position |

### Help & Diagnostics
| Key | Function |
|-----|----------|
| **?** | Show help (displayed in status bar) |
| **F1** | Dump scene diagnostics to console/log |

**Status Bar** (Top of Screen):
- Shows contextual hints based on current mode:
  - **Default mode**: Camera controls, browser, grid, save/load
  - **Placement mode**: Click to place, right-click to cancel
  - **Image selected**: Drag, rotate, scale, layer, clone, delete
- Always shows **"?: Help"** for quick reference
- Right side displays mouse coordinates in world space

---

## Standard Workflow

### Creating and Saving Your First Map (v2.0)

1. **Start Editor** → Project Manager appears
2. **Create New Map** → Click "Create New Map" button
3. **Load Images** → Press **L** to load a library, or use a library already in the browser
4. **Browse Images** → Press **B** to open browser, click folders to expand
5. **Place Images** → Click thumbnails, then click on map to place
6. **Arrange Scene**:
   - Click and drag images to position them (direct manipulation)
   - Use **+/-** to scale
   - Use **Q/E** to rotate (Q = counter-clockwise, E = clockwise)
   - Use **Page Up/Down** to layer
   - Press **C** to clone selected image
7. **Add Grid** (optional) → Press **G** to show player grid, **H** to toggle square/hex
8. **Save Map**:
   - Press **Ctrl+Shift+S**
   - Enter map title (first save only)
   - Click "Save"
   - **⚠ SAVE YOUR IDs!** (shown in warning dialog on first save)
   - Subsequent saves are instant (no dialog)

### Loading an Existing Map (v2.0)

**Method 1: Project Manager (Recommended)**
1. Open Project Manager (appears on startup)
2. Find your map in the list (shows title and date)
3. Click **"Load (Edit)"** for editing or **"Load (View)"** for read-only
4. Map loads instantly with full history

**Method 2: Add by ID**
1. In Project Manager, click **"Add Map by ID"**
2. Enter your **Editor ID**
3. Click "Load"
4. Map loads and is added to your project list with its actual title

**Method 3: Keyboard Shortcut**
1. Press **Ctrl+Shift+L** to open Load dialog
2. Enter your Editor ID
3. Click "Fetch Versions" to see all saved versions
4. Click any version to load it (latest is marked)

### Sharing with Players

1. **Get Player ID**:
   - Press **Ctrl+I** to display your map IDs, OR
   - In Project Manager, click **"Copy IDs"** on your map
2. **Copy the Player ID** (the second one)
3. **Share with your players** (Discord, email, etc.)
4. **Players load the map**:
   - They open the Project Manager (or press Ctrl+Shift+L)
   - Click "Add Map by ID"
   - Enter the **Player ID**
   - Load the map
   - They see the map in **read-only Player Mode** (locked, no editing)

---

## Understanding the Two IDs

Every map has **two unique IDs**:

### Editor ID (DM Only - Keep Secret!)
- **Purpose**: Full control - edit, save new versions, delete
- **Who needs it**: Only you (the Dungeon Master)
- **Security**: Never share this! If lost, you cannot edit your map again
- **Where to save it**: Text file, password manager, Project Manager (automatic)

### Player ID (Share with Players)
- **Purpose**: View-only access to the latest version
- **Who needs it**: Your players
- **Security**: Safe to share - players cannot edit or save changes
- **How to share**: Discord, email, shared document

**Important**: Both IDs are **permanent** and **cannot be changed**. If you lose your Editor ID, you lose edit access to your map forever. The Project Manager stores them locally, but always keep a backup!

---

## Project Manager (v2.0)

The Project Manager is your central hub for managing maps and libraries.

### Features

**Map Management**:
- View all your saved maps in one list
- Shows map title, Editor ID, and last edited date
- Add maps by ID (loads actual title from server)
- Load maps in Edit or View mode
- Update map titles and re-save to server
- Copy IDs to clipboard for sharing
- Delete maps from server (soft delete with confirmation)

**Library Management**:
- Libraries persist between sessions
- Default library auto-loads on startup (if set)
- Add custom libraries via URL
- Libraries load lazily (images download only when folder expanded)

**Data Portability**:
- **Export**: Save your project data (map IDs, library URLs) to JSON file
- **Import**: Restore from backup on new computer or after reinstall
- Useful for backups and transferring between devices

### Workflow Tips

1. **First Time**: Create a map, save it, IDs are automatically stored in Project Manager
2. **Adding Existing Maps**: Use "Add Map by ID" to import maps you created elsewhere
3. **Backups**: Export your project data regularly to keep a backup of all your map IDs
4. **Organizing**: Rename maps with descriptive titles using "Update Title"
5. **Cleanup**: Delete old test maps or unused versions

---

## File Formats

### Map File Format (JSON)

Maps are saved as JSON with this structure:

```json
{
  "mapName": "Tavern Battle",
  "mapAuthor": "DM Steve",
  "placedImages": [
    {
      "imagePath": "http://example.com/tree.png",
      "positionX": 5.2,
      "positionY": 0.5,
      "positionZ": 3.1,
      "rotationY": 45.0,
      "scaleX": 1.2,
      "scaleY": 1.2,
      "scaleZ": 1.2,
      "layerOrder": 5,
      "defaultLayer": 5
    }
  ],
  "textLabels": [
    {
      "text": "Entrance",
      "positionX": 10.0,
      "positionY": 0.5,
      "positionZ": 5.0,
      "fontSize": 9,
      "layerOrder": 100
    }
  ]
}
```

**Key Fields**:
- `mapName`: Display name of your map
- `mapAuthor`: Your name (optional)
- `placedImages[]`: Array of all images on the map
  - `imagePath`: URL where the image is hosted
  - `position`: X, Y, Z coordinates (Y is vertical, should be 0.5 for ground)
  - `rotationY`: Rotation in degrees (0-360)
  - `scale`: Size multiplier (1.0 = original size)
  - `layerOrder`: Render order (higher = in front)
- `textLabels[]`: Array of text labels on the map

### Image Library Format (JSON)

Custom image libraries use this structure:

```json
{
  "title": "Fantasy Forest Assets",
  "author": "Artist Name",
  "description": "Trees, rocks, and forest creatures",
  "usePositionSorting": false,
  "images": [
    {
      "name": "Oak Tree",
      "url": "http://example.com/oak-tree.png",
      "defaultLayer": 5,
      "defaultScale": 1.0
    },
    {
      "name": "Boulder",
      "url": "http://example.com/boulder.png",
      "defaultLayer": 3,
      "defaultScale": 0.8
    }
  ]
}
```

**Key Fields**:
- `title`: Library name (shown in browser folder)
- `author`: Creator name (optional)
- `description`: Library description (optional)
- `usePositionSorting`: Enable Z-position based depth sorting for isometric/angled artwork (default: false)
  - **false**: Traditional layering - layer numbers determine render order
  - **true**: Isometric mode - objects closer to viewer (lower Z) render in front, even on same layer
  - Perfect for 45° perspective assets showing building fronts, character sides, etc.
  - Allows natural depth perception without manually managing hundreds of layers
- `images[]`: Array of available images
  - `name`: Display name in browser
  - `url`: Direct link to PNG image (must support CORS)
  - `defaultLayer`: Initial layer when placed (higher = in front)
  - `defaultScale`: Initial size multiplier (1.0 = full size)

**Image Requirements**:
- Format: PNG with transparency
- Hosting: Must allow CORS (cross-origin requests)
- Recommended services: Imgur, GitHub, Google Drive (with public link)

**When to Use Position Sorting**:
- ✅ Use for isometric/angled artwork (buildings, characters with visible sides/fronts)
- ✅ Use when objects should naturally overlap based on map position
- ❌ Don't use for pure top-down assets (trees, floor tiles viewed from directly above)
- ❌ Don't use when you need precise manual layer control

---

## Tips and Tricks

### Workflow Tips

1. **Save Often**: Press Ctrl+Shift+S regularly. Each save creates a new version, so you can go back if needed.

2. **Use Layers Strategically**:
   - Background (floor tiles): Layer 0-5
   - Props (furniture, trees): Layer 5-10
   - Characters/monsters: Layer 10-20
   - Grid overlay: Layer 0 (or use [ and ] to adjust)

3. **Clone for Efficiency**: Need multiple trees? Place one, scale/rotate it, then press **C** to clone it. Clones get random rotation and ±10% scale variation automatically.

4. **Grid Visibility**: Use **G** to toggle grid on/off while building. Use **H** to switch between square and hexagon grids. Turn it on for players to see movement.

5. **Test Player View**: Load your map using the **Player ID** (via Project Manager → Load (View)) to see exactly what your players will see (read-only mode with limited controls).

6. **Direct Manipulation**: Just click and drag any image - no need to select it first. The selection happens automatically on click.

7. **Lazy Loading**: Libraries only download images when you expand the folder. This saves bandwidth - expand only the libraries you're currently using.

### Image Placement Tips

1. **Variation is Automatic**: Each placed image gets random rotation (0-360°) and scale (±10%) for natural variety.

2. **Pixel-Perfect Selection**: The editor automatically ignores nearly-transparent pixels (alpha < 1%) when clicking. This means:
   - Clicking on transparent parts of a tree won't select it - the image behind will be selected instead
   - Semi-transparent images (even 30% opacity) select reliably
   - When multiple images overlap, the topmost (highest layer) image with non-transparent pixels is selected
   - Makes it easy to select objects precisely without fighting with transparent areas

3. **Layering Conflicts?** Use Page Up/Down to adjust which objects appear in front. Higher layer = in front.

4. **Precise Placement**: Zoom in (mouse wheel) for pixel-perfect positioning. Drag images while zoomed.

5. **Browser Thumbnails**: Small thumbnails = large images (like backgrounds). Large thumbnails = small props.

6. **Rotation Memory**: Q rotates counter-clockwise, E rotates clockwise (15° per press). Remember: Q = Quit turning right, E = Enter turning right.

### Library Management (v2.0)

1. **Default Library**: Set a default library URL in Project Manager - it auto-loads on startup.

2. **Custom Libraries**:
   - Create JSON file following the format above
   - Host on a public URL (must support CORS)
   - Press **L** and enter the URL
   - Library appears in browser
   - Click folder to expand and download images

3. **Force Reload**: If you update a library JSON, press **L** and re-enter the URL. The editor will clear the cache and reload fresh data.

4. **Image Hosting**: Use Imgur, GitHub, or any service that provides direct PNG links with CORS enabled.

5. **Remove Libraries**: Click the red **X** button on top-right of library folder to remove it from browser.

### Save/Load Best Practices (v2.0)

1. **First Save**: When you save for the first time, immediately copy both IDs to a safe place. The Project Manager stores them, but keep a backup!

2. **Project Manager**: Let the Project Manager track your maps automatically. It stores titles, IDs, and dates locally.

3. **Retrieve IDs Later**: Press **Ctrl+I** anytime to see your current map's IDs.

4. **Version History**: Each save creates a new version. Load dialog shows all versions with timestamps. Latest is marked.

5. **Export Project Data**: Use Project Manager → Export to save all your map IDs and library URLs to a JSON file. Keep this as a backup!

6. **Import on New Computer**: Use Project Manager → Import to restore all your maps and libraries from backup.

### Sharing with Players (v2.0)

1. **Player Experience**: When players load with Player ID, they see:
   - The map in read-only mode (locked, cannot edit)
   - No browser, no save buttons, no manipulation controls
   - Camera controls work (WASD, zoom)
   - Grid toggle works (G key, H to switch types)

2. **Update Maps**: When you save a new version, players reload (Project Manager or Ctrl+Shift+L with same Player ID) to see changes.

3. **Multiple Maps**: Create separate maps for different encounters. Use Project Manager to organize them. Export your project data for backups!

4. **Share Libraries Too**: Share your library URLs with other DMs. They can press **L** and load your custom libraries.

---

## Troubleshooting

### "Map file not found" when loading
- **Cause**: Wrong Editor ID or map doesn't exist on server
- **Solution**: Check your saved Editor ID in Project Manager, make sure you're using the correct one

### Images not appearing after load
- **Cause**: Image URLs changed or hosting is down
- **Solution**: Use reliable hosting (Imgur, GitHub). Check image URLs in browser.

### Can't save - Error messages
- **Cause**: Server connection issue or invalid map data
- **Solution**: Check internet connection. Try creating a new map. Check browser console (F12) for errors.

### Grid not visible
- **Cause**: Grid layer is behind everything OR grid is turned off
- **Solution**: Press **G** to toggle grid on. Press **]** (right bracket) to move grid layer up in front.

### Controls not working / Cannot edit map
- **Cause**: Loaded map with Player ID (read-only mode, locked)
- **Solution**: Reload the map using your **Editor ID** instead. Player Mode cannot be switched to Editor Mode - you must reload with the correct ID.
- **Note**: If you don't have the Editor ID, you cannot edit the map.

### Library images not loading
- **Cause**: Haven't expanded the library folder yet (lazy loading)
- **Solution**: Click on the library folder to expand it. Images download on-demand.

### Delete button "X" not visible on libraries
- **Cause**: Font rendering issue (should be fixed in v2.0)
- **Solution**: Updated to include `maskable = false` for better rendering. Restart editor if issue persists.

### Selection not working on transparent images
- **Cause**: Clicking on fully transparent pixels (alpha threshold)
- **Solution**: Click on visible parts of the image (even 30% opacity works). Threshold is very low (1%) in v2.0.

### Can't find Project Manager
- **Cause**: Project Manager shows on startup automatically
- **Solution**: Close and restart the application. Project Manager appears at launch. (Keyboard shortcut may be added in future updates)

---

## What's New in v2.2

### Major Features
- 🎨 **Tablet & Touch Support**: Status bar buttons are now clickable for full functionality on tablets and touch devices
- 🎨 **Context-Aware UI**: Button bar shows only relevant actions based on current mode (placement/editing/browsing)

### Quality of Life Improvements
- 🎯 **Auto-Close Dialogs**: Library load dialog closes automatically on success
- 🎯 **Streamlined Workflows**: Removed redundant "last chance" ID warning (IDs accessible via Ctrl+I or Project Manager)
- 🎯 **Exact Cloning**: Clone function creates exact duplicates without random variation
- 🎯 **Improved Click Responsiveness**: Splash screen and UI buttons respond immediately to input

---

## What's New in v2.0

### Major Features
- ✨ **Project Manager**: Central hub for managing maps and libraries
- ✨ **Isometric/Angled Image Support**: Libraries can enable Z-position depth sorting via `usePositionSorting` flag
- ✨ **Lazy Loading**: Libraries download images only when needed (saves bandwidth)
- ✨ **Add Maps by ID**: Import existing maps with automatic title loading
- ✨ **Map Title Management**: Rename maps and re-save to server
- ✨ **Delete Confirmation**: Soft-delete maps with confirmation dialog
- ✨ **Import/Export**: Backup and restore project data
- ✨ **Toast Notifications**: Visual feedback for save/load/delete operations
- ✨ **Status Bar**: Contextual hints at top of screen with "?: Help" always visible
- ✨ **Hexagon Grid**: Switch between square and hex grids with H key

### Quality of Life Improvements
- 🎯 **Better Transparent Selection**: Alpha threshold lowered to 1% (was 10%) - semi-transparent images select easily
- 🎯 **Swapped Q/E Rotation**: Q = counter-clockwise, E = clockwise (more intuitive)
- 🎯 **Force Library Reload**: Re-entering library URL clears cache and reloads fresh
- 🎯 **Library Delete Button**: Visible "X" on library folders (fixed rendering issue)
- 🎯 **Dialog Hotkey Blocking**: WASD and other hotkeys disabled while typing in dialogs
- 🎯 **Map Titles in Lists**: Shows actual map names, not generated "Map XXXXXXXX"

### Technical Improvements
- ⚙️ Server integration with versioning system
- ⚙️ Persistent project tracking via ProjectTracker
- ⚙️ WebGL-compatible texture-based grid rendering
- ⚙️ Improved dialog z-ordering and visibility
- ⚙️ Better font rendering with `maskable = false` flags
- ⚙️ Pixel-perfect click detection for images of all sizes

---

## Technologies Used

**Built with Unity 6** (Universal Render Pipeline)
**Server**: PHP 8.1 + MySQL 8.0
**Platform**: WebGL (browser-based) + Desktop builds

---

## Additional Documentation

- **CLAUDE.md**: Developer documentation and technical details
- **SERVER_DESIGN.md**: Server architecture and API endpoints
- **DEBUGGING.md**: Debug tools and troubleshooting for developers

---

**Questions or Issues?** Contact your DM or check the documentation files.

**Version**: 2.2
**Last Updated**: 2025-01-20
