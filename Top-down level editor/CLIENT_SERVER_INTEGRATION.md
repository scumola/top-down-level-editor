# Client-Server Integration Guide

## Setup in Unity

### 1. Create ServerManager GameObject

1. In Unity Hierarchy, create an empty GameObject named "ServerManager"
2. Add the `ServerManager` component to it
3. In the Inspector:
   - **Server Url**: `http://localhost:8000` (for local testing)
   - **Map Manager**: Drag the MapManager GameObject here
   - **Map Id Manager**: Drag the MapIdManager GameObject here

### 2. Update MapIdManager GameObject

1. Select the MapIdManager GameObject
2. In the Inspector:
   - **Server Base Url**: `http://localhost:8000` (for local testing)
   - **Canvas**: Drag your Canvas here (if not auto-assigned)

### 3. Hook Up Server Save/Load

The ServerManager provides these public methods:
- `CreateNewMap()` - Creates a new map on the server
- `SaveCurrentMap()` - Saves current map to server
- `LoadMap(string mapId)` - Loads a map from server
- `GetVersions(string mapId)` - Lists all versions

---

## Usage Flow

### Creating a New Map

```csharp
// Get ServerManager reference
ServerManager serverManager = FindObjectOfType<ServerManager>();

// Create new map (this will generate IDs)
serverManager.CreateNewMap();

// When complete, IDs are automatically stored in MapIdManager
// You can then press Ctrl+I to see the IDs
```

### Saving to Server

**Option 1: Automatic (if IDs already exist)**
```csharp
serverManager.SaveCurrentMap();
```

**Option 2: First-time save (creates new map if no IDs)**
```csharp
serverManager.SaveCurrentMap();  // Will call CreateNewMap first if needed
```

### Loading from Server

```csharp
// Using editor ID
serverManager.LoadMap("YOUR_EDITOR_ID");

// Or using player ID
serverManager.LoadMap("YOUR_PLAYER_ID");
```

### Display IDs Dialog

Press **Ctrl+I** in play mode to display:
- Editor ID (for DM to save)
- Player ID (for sharing)

---

## Hotkey Integration

### Server Hotkeys (Editor Mode Only)

- **Ctrl+N**: Create new map on server (generates editor/player IDs)
- **Ctrl+Shift+S**: Save current map to server
- **Ctrl+Shift+L**: Load map from server (using stored editor ID)
- **Ctrl+I**: Display map IDs dialog

### Local File Hotkeys (Built Game Only)

- **Ctrl+S**: Save map locally (file-based, disabled in Unity Editor)
- **Ctrl+L**: Load map locally (file-based, disabled in Unity Editor)

**Note:** Local save/load hotkeys are disabled in the Unity Editor to avoid conflicts with Unity's built-in shortcuts. Server save/load hotkeys work in both Editor and built game.

---

## Testing the Integration

### 1. Start the PHP Server

```bash
cd "/home/steve/Top-down level editor/Top-down level editor/server"
php -S localhost:8000
```

### 2. In Unity Play Mode

**Test Sequence:**

1. **Create a new map:**
   - Open Unity Console
   - In Console, run: `FindObjectOfType<ServerManager>().CreateNewMap();`
   - Or create a test button that calls this method
   - Check console for "Map created!" message with IDs

2. **View IDs:**
   - Press **Ctrl+I**
   - You should see both Editor ID and Player ID

3. **Place some images on the map**
   - Use the image browser or test image placement

4. **Save to server:**
   - Run: `FindObjectOfType<ServerManager>().SaveCurrentMap();`
   - Check console for "Map saved successfully!" message

5. **Clear the map:**
   - Run: `FindObjectOfType<ImageManager>().ClearAllImages();`

6. **Load from server:**
   - Run: `FindObjectOfType<ServerManager>().LoadMap("YOUR_EDITOR_ID");`
   - Map should reload from server!

---

## WebGL URL Parameter Support

When you build for WebGL, the app can automatically load a map from a URL parameter.

### URL Format

```
http://yoursite.com/index.html?map=YOUR_MAP_ID
```

### Implementation (Coming Soon)

The `MapIdManager.LoadMapFromId()` method is ready. You'll need to add JavaScript in the WebGL template to:
1. Read the `map` parameter from the URL
2. Pass it to Unity via `SendMessage()`
3. Call `MapIdManager.LoadMapFromId(mapId)`

---

## Callbacks for UI Integration

ServerManager provides callbacks you can subscribe to:

```csharp
ServerManager serverManager = FindObjectOfType<ServerManager>();

// When map is created
serverManager.OnMapCreated += (editorId, playerId) => {
    Debug.Log($"Created map with IDs: {editorId}, {playerId}");
    // Show success dialog, etc.
};

// When map is saved
serverManager.OnMapSaved += (version) => {
    Debug.Log($"Map saved as version {version}");
    // Show "Saved!" notification
};

// When map is loaded
serverManager.OnMapLoaded += (mapData, mode) => {
    Debug.Log($"Loaded map in {mode} mode");
    // Update UI based on mode
};

// When error occurs
serverManager.OnError += (errorMessage) => {
    Debug.LogError($"Server error: {errorMessage}");
    // Show error dialog
};
```

---

## Production Deployment

When deploying to your production server:

1. **Update ServerManager:**
   - Change `serverUrl` to your production URL (e.g., `http://yoursite.com/map-server`)

2. **Update MapIdManager:**
   - Change `serverBaseUrl` to match

3. **Deploy PHP files:**
   - Upload `server/` directory to your web server
   - Update `config.php` with production database credentials
   - Ensure MySQL database is created and schema.sql is run

4. **Test endpoints:**
   - Use curl or Postman to test each endpoint
   - Verify CORS headers are working for WebGL

---

## Troubleshooting

### "Database connection failed"
- Verify MySQL is running
- Check credentials in `server/config.php`
- Ensure database `dnd_maps` exists

### CORS errors in Unity
- Check `server/config.php` has correct CORS headers
- `CORS_ORIGIN` should be `*` for testing, or your domain in production

### Map not saving
- Check Unity Console for errors
- Verify ServerManager has references to MapManager and MapIdManager
- Test server endpoint with curl to isolate issue

### Map not loading
- Check that map ID is correct
- Verify map was actually saved (check MySQL database)
- Test load endpoint with curl

---

## Database Queries for Debugging

```bash
# Connect to MySQL
mysql -u steve -p -h 10.0.0.27 dnd_maps

# List all maps
SELECT editor_id, player_id, created_at FROM maps;

# List versions for a map
SELECT mv.version_number, mv.created_at
FROM map_versions mv
JOIN maps m ON mv.map_id = m.id
WHERE m.editor_id = 'YOUR_EDITOR_ID';

# View map data
SELECT mv.map_data
FROM map_versions mv
JOIN maps m ON mv.map_id = m.id
WHERE m.editor_id = 'YOUR_EDITOR_ID'
ORDER BY mv.version_number DESC
LIMIT 1;
```

---

**Last Updated**: 2025-01-17
**Status**: Ready for Testing
