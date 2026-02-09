# Server-Side Architecture Design

## Overview
Simplified, password-less D&D map sharing system using PHP and MySQL with unique access IDs. Images are loaded directly from URLs (no server-side caching). Map data stored as JSON BLOB for simplicity and future-proofing.

---

## Database Schema

### Table: `maps`
```sql
CREATE TABLE maps (
    id INT AUTO_INCREMENT PRIMARY KEY,
    editor_id VARCHAR(32) UNIQUE NOT NULL,
    player_id VARCHAR(32) UNIQUE NOT NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_editor_id (editor_id),
    INDEX idx_player_id (player_id)
);
```

### Table: `map_versions`
```sql
CREATE TABLE map_versions (
    id INT AUTO_INCREMENT PRIMARY KEY,
    map_id INT NOT NULL,
    version_number INT NOT NULL,
    map_data LONGBLOB NOT NULL,  -- Store entire JSON as binary blob
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (map_id) REFERENCES maps(id) ON DELETE CASCADE,
    UNIQUE KEY unique_map_version (map_id, version_number),
    INDEX idx_map_id (map_id)
);
```

**Design Rationale:**
- **LONGBLOB instead of JSON type**: Simpler, future-proof. If map format changes, no database schema changes needed.
- **No image cache**: Client already has smart image loader with caching. Images loaded directly from URLs.
- **No map_name field**: Stored inside map_data JSON blob.

---

## Access ID Generation

### Function: Generate Unique IDs
```php
function generateAccessId($length = 32) {
    $characters = '0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ';
    $id = '';
    $max = strlen($characters) - 1;

    for ($i = 0; $i < $length; $i++) {
        $id .= $characters[random_int(0, $max)];
    }

    return $id;
}

function generateUniqueIds($db) {
    do {
        $editorId = generateAccessId(32);
        $playerId = generateAccessId(32);

        // Verify uniqueness
        $stmt = $db->prepare("SELECT COUNT(*) FROM maps WHERE editor_id = ? OR player_id = ? OR editor_id = ? OR player_id = ?");
        $stmt->execute([$editorId, $editorId, $playerId, $playerId]);
        $exists = $stmt->fetchColumn() > 0;

    } while ($exists);

    return ['editor' => $editorId, 'player' => $playerId];
}
```

**ID Length:** 32 characters = 62^32 ≈ 2.3×10^57 combinations (impossible to brute force)

---

## API Endpoints

All endpoints are simple PHP files in the same directory.

### 1. Create New Map
**File**: `create.php`

**Method**: `POST`

**Request**: Empty body

**Response**:
```json
{
    "success": true,
    "editor_id": "xY7kP9mQ2nL3vB4wR5tA6cD8eF1gH3jK",
    "player_id": "sD8fG1hJ6cV9xZ0mN4bK7pQ2rT5uW8yA",
    "editor_url": "http://yoursite.com/editor.html?map=xY7kP9mQ2nL3vB4wR5tA6cD8eF1gH3jK",
    "player_url": "http://yoursite.com/player.html?map=sD8fG1hJ6cV9xZ0mN4bK7pQ2rT5uW8yA"
}
```

**Logic**:
1. Generate unique editor_id and player_id
2. Insert into maps table
3. Return both IDs and full URLs

---

### 2. Save Map
**File**: `save.php`

**Method**: `POST`

**Request**:
```json
{
    "editor_id": "xY7kP9mQ2nL3vB4wR5tA6cD8eF1gH3jK",
    "player_id": "sD8fG1hJ6cV9xZ0mN4bK7pQ2rT5uW8yA",
    "map_data": {
        "mapName": "My Dungeon",
        "imageData": [
            {
                "texturePath": "http://example.com/tree.png",
                "position": {"x": 1.5, "y": 0.5, "z": 2.3},
                "rotation": {"x": 0, "y": 45, "z": 0},
                "scale": {"x": 1.2, "y": 1.2, "z": 1.2},
                "layerOrder": 5
            }
        ]
    }
}
```

**Response**:
```json
{
    "success": true,
    "version": 2,
    "message": "Map saved successfully"
}
```

**Logic**:
1. **CRITICAL**: Verify BOTH editor_id AND player_id match the same map
2. If match found, insert new version into map_versions
3. Keep only last 10 versions (delete older ones)
4. Return new version number

**Security**: Requiring both IDs prevents brute-force attacks. Attacker would need both IDs (2^512 combinations = impossible).

---

### 3. Load Map
**File**: `load.php`

**Method**: `GET`

**Parameters**:
- `id`: editor_id or player_id (required)
- `version`: version number (optional, defaults to latest)

**Examples**:
- `load.php?id=xY7kP9mQ2nL3vB4wR5tA6cD8eF1gH3jK` - Load latest with editor_id
- `load.php?id=sD8fG1hJ6cV9xZ0mN4bK7pQ2rT5uW8yA` - Load latest with player_id
- `load.php?id=xY7kP9mQ2nL3vB4wR5tA6cD8eF1gH3jK&version=3` - Load version 3 (editor only)

**Response**:
```json
{
    "success": true,
    "mode": "editor",
    "version": 2,
    "map_data": {
        "mapName": "My Dungeon",
        "imageData": [...]
    }
}
```

**Logic**:
1. Check if ID is editor_id or player_id
2. Return mode: "editor" or "player"
3. If version specified and mode is "player", return error (only editor can load old versions)
4. Return requested version (or latest if not specified)

---

### 4. List Versions
**File**: `versions.php`

**Method**: `GET`

**Parameters**:
- `id`: editor_id or player_id (required)

**Example**: `versions.php?id=xY7kP9mQ2nL3vB4wR5tA6cD8eF1gH3jK`

**Response**:
```json
{
    "success": true,
    "versions": [
        {"version": 2, "created_at": "2025-01-17 14:30:00"},
        {"version": 1, "created_at": "2025-01-17 13:15:00"}
    ]
}
```

**Logic**:
1. Find map by editor_id or player_id
2. Return list of all available versions with timestamps
3. Ordered newest to oldest

---

## Security Model

### Threat Prevention

**Brute Force Protection:**
- 32-character IDs = 62^32 ≈ 2.3×10^57 combinations per ID
- Requiring BOTH IDs for writes = 62^64 ≈ 5.3×10^114 combinations
- **Result**: Brute force database nuking is mathematically impossible

**MITM Attack Limitation:**
- Without HTTPS, man-in-the-middle attacks are possible
- However, attacker can only compromise maps they're actively sniffing
- Cannot perform mass attacks or affect other users' maps
- Versioning system provides recovery mechanism
- **Trade-off**: Acceptable risk given no-password requirement

**Write Protection:**
- Writes require BOTH editor_id AND player_id
- Random guessing fails (need both correct IDs)
- Only targeted MITM attack on specific user could succeed
- Limits attack surface to single map per sniffed session

**No User Accounts:**
- No passwords to steal or leak
- No email addresses to harvest
- No personal information stored
- Editor responsible for keeping editor_id safe

### Input Validation

```php
// Validate map data size (max 10MB)
if (strlen($mapData) > 10 * 1024 * 1024) {
    die(json_encode(['error' => 'Map data too large']));
}

// Validate JSON format
$decoded = json_decode($mapData);
if ($decoded === null) {
    die(json_encode(['error' => 'Invalid JSON']));
}
```

---

## Unity Client Integration

### Initial Load Flow

```
User opens URL: http://yoursite.com/editor.html?map=xY7kP9mQ2nL3vB4wR5tA6cD8eF1gH3jK

1. Unity WebGL starts
2. JavaScript reads URL parameter "map"
3. Sends ID to Unity via SendMessage()
4. Unity calls LoadMapFromId(id)
5. Unity makes GET request to load.php?id=...
6. Server returns map data + mode ("editor" or "player")
7. Unity loads map
8. If mode == "player", disable editor controls & Tab key
9. If mode == "editor", store both editor_id and player_id locally
```

### Save Flow

```
User presses Ctrl+S in editor mode:

1. Unity checks if map has both IDs stored
2. If first save (no IDs):
   - Call create.php
   - Show dialog with editor_id and player_id
   - Store both IDs locally
   - Provide URLs for copying
3. If already saved:
   - Call save.php with editor_id + player_id + map_data
4. Server creates new version
5. Server keeps last 10 versions only
```

### URL Parameters

- `map`: Access ID (editor or player) - launches in appropriate mode

**Examples**:
- `http://site.com/editor.html?map=abc123...` - Editor mode (if abc123 is editor_id)
- `http://site.com/player.html?map=xyz789...` - Player mode (if xyz789 is player_id)
- Both URLs can use the same HTML file, mode is determined by which ID is used

### Client-Side Storage

```csharp
// Store IDs when map is created or loaded in editor mode
PlayerPrefs.SetString("current_editor_id", editorId);
PlayerPrefs.SetString("current_player_id", playerId);

// Retrieve for saving
string editorId = PlayerPrefs.GetString("current_editor_id", "");
string playerId = PlayerPrefs.GetString("current_player_id", "");
```

### Hotkey: Display Map IDs (Ctrl+I)

Shows dialog with:
- Editor ID (for DM to save/reload)
- Player ID (for sharing with players)
- Both URLs pre-formatted for easy copying

---

## Image Loading

### Direct URL Loading

Images are loaded directly from their URLs (no server proxy needed):

```csharp
IEnumerator LoadImageFromUrl(string imageUrl)
{
    using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(imageUrl))
    {
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            Texture2D texture = DownloadHandlerTexture.GetContent(request);
            // Apply to image plane
        }
        else
        {
            Debug.LogError($"Failed to load image from {imageUrl}: {request.error}");
        }
    }
}
```

**Client-Side Cache** (already implemented):
```csharp
// ImageManager already caches textures
Dictionary<string, Texture2D> textureCache = new Dictionary<string, Texture2D>();
```

**CORS Considerations**:
- Image URLs must have CORS headers allowing cross-origin access
- Or use CORS-friendly hosting (Imgur, GitHub, etc.)
- No server-side caching needed

---

## PHP Implementation Structure

```
server/
├── create.php          # Create new map
├── save.php            # Save map (requires both IDs)
├── load.php            # Load map
├── versions.php        # List versions
├── includes/
│   ├── db.php          # Database connection
│   ├── auth.php        # ID validation
│   └── utils.php       # Helper functions (generateAccessId, etc.)
└── config.php          # Configuration (DB credentials, etc.)
```

**Simple structure** - all endpoints in root directory for easy deployment.

---

## Version Management Logic

```php
function saveMapVersion($db, $editorId, $playerId, $mapData) {
    // Verify BOTH IDs belong to same map
    $stmt = $db->prepare("SELECT id FROM maps WHERE editor_id = ? AND player_id = ?");
    $stmt->execute([$editorId, $playerId]);
    $mapId = $stmt->fetchColumn();

    if (!$mapId) {
        return ['success' => false, 'error' => 'Invalid credentials'];
    }

    // Get next version number
    $stmt = $db->prepare("SELECT MAX(version_number) FROM map_versions WHERE map_id = ?");
    $stmt->execute([$mapId]);
    $maxVersion = $stmt->fetchColumn() ?: 0;
    $newVersion = $maxVersion + 1;

    // Save new version (store JSON as blob)
    $stmt = $db->prepare("INSERT INTO map_versions (map_id, version_number, map_data) VALUES (?, ?, ?)");
    $stmt->execute([$mapId, $newVersion, $mapData]);

    // Delete old versions (keep last 10)
    if ($newVersion > 10) {
        $stmt = $db->prepare("DELETE FROM map_versions WHERE map_id = ? AND version_number < ?");
        $stmt->execute([$mapId, $newVersion - 10]);
    }

    return ['success' => true, 'version' => $newVersion];
}
```

---

## Future Enhancements

1. **Real-time Sync**: WebSocket for multiple viewers to see DM's changes live
2. **Fog of War**: DM-controlled visibility areas in player mode
3. **Chat System**: Built-in text chat
4. **Token System**: Player character tokens with drag-and-drop
5. **Dice Roller**: Integrated dice rolling with results visible to all players
6. **Audio**: Ambient sounds attached to map locations
7. **Drawing Tools**: Freehand drawing for tactical planning
8. **Measurements**: Distance and area measurement tools

---

## Deployment Checklist

- [ ] Set up MySQL database
- [ ] Configure PHP environment (7.4+ recommended, 8.0+ supported)
- [ ] Create database tables (maps, map_versions)
- [ ] Configure database credentials in config.php
- [ ] Upload PHP files to server
- [ ] Configure CORS headers if needed (for cross-origin requests)
- [ ] Set up database backup system
- [ ] Test create.php endpoint
- [ ] Test save.php endpoint with both IDs
- [ ] Test load.php endpoint
- [ ] Test versions.php endpoint
- [ ] Test Unity WebGL client integration
- [ ] Verify version management (10 version limit)
- [ ] Monitor server logs for errors

---

## Testing Locally

**Requirements**:
- PHP 7.4+ with MySQLi extension
- MySQL/MariaDB server
- Apache or PHP built-in server

**Setup**:
```bash
# Start MySQL
sudo systemctl start mysql

# Create database
mysql -u root -p
CREATE DATABASE dnd_maps;

# Start PHP built-in server
cd server/
php -S localhost:8000
```

**Test Endpoints**:
```bash
# Create new map
curl -X POST http://localhost:8000/create.php

# Save map
curl -X POST http://localhost:8000/save.php \
  -H "Content-Type: application/json" \
  -d '{"editor_id":"abc...","player_id":"xyz...","map_data":{...}}'

# Load map
curl http://localhost:8000/load.php?id=abc123...

# List versions
curl http://localhost:8000/versions.php?id=abc123...
```

---

**Last Updated**: 2025-01-17
**Status**: Design Complete, Ready for Implementation
