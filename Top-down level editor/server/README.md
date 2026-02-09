# D&D Map Server - Setup and Testing Guide

## Quick Start

### 1. Prerequisites
- PHP 7.4+ with MySQLi extension
- MySQL or MariaDB server
- Command line access

### 2. Database Setup

```bash
# Start MySQL (if not already running)
sudo systemctl start mysql

# Connect to MySQL
mysql -u root -p

# Create database and user (in MySQL prompt)
CREATE DATABASE dnd_maps;
USE dnd_maps;
SOURCE schema.sql;  # Or paste the SQL from schema.sql

# Exit MySQL
EXIT;
```

### 3. Configure Server

Edit `config.php` and update:
```php
define('DB_HOST', 'localhost');
define('DB_NAME', 'dnd_maps');
define('DB_USER', 'root');
define('DB_PASS', '');  # Your MySQL password
define('BASE_URL', 'http://localhost:8000');
```

### 4. Start PHP Server

```bash
cd server/
php -S localhost:8000
```

Server will be running at: http://localhost:8000

---

## Testing Endpoints

### 1. Create New Map

```bash
curl -X POST http://localhost:8000/create.php
```

**Expected Response:**
```json
{
  "success": true,
  "editor_id": "abc123...",
  "player_id": "xyz789...",
  "editor_url": "http://localhost:8000/editor.html?map=abc123...",
  "player_url": "http://localhost:8000/player.html?map=xyz789..."
}
```

**Save these IDs for the next tests!**

---

### 2. Save Map

```bash
curl -X POST http://localhost:8000/save.php \
  -H "Content-Type: application/json" \
  -d '{
    "editor_id": "YOUR_EDITOR_ID_HERE",
    "player_id": "YOUR_PLAYER_ID_HERE",
    "map_data": {
      "mapName": "Test Map",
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
  }'
```

**Expected Response:**
```json
{
  "success": true,
  "version": 1,
  "message": "Map saved successfully"
}
```

---

### 3. Load Map (Editor)

```bash
curl "http://localhost:8000/load.php?id=YOUR_EDITOR_ID_HERE"
```

**Expected Response:**
```json
{
  "success": true,
  "mode": "editor",
  "version": 1,
  "editor_id": "abc123...",
  "player_id": "xyz789...",
  "map_data": {
    "mapName": "Test Map",
    "imageData": [...]
  }
}
```

---

### 4. Load Map (Player)

```bash
curl "http://localhost:8000/load.php?id=YOUR_PLAYER_ID_HERE"
```

**Expected Response:**
```json
{
  "success": true,
  "mode": "player",
  "version": 1,
  "map_data": {
    "mapName": "Test Map",
    "imageData": [...]
  }
}
```

Note: Player response does NOT include editor_id or player_id.

---

### 5. List Versions

```bash
curl "http://localhost:8000/versions.php?id=YOUR_EDITOR_ID_HERE"
```

**Expected Response:**
```json
{
  "success": true,
  "versions": [
    {"version": 1, "created_at": "2025-01-17 14:30:00"}
  ]
}
```

---

### 6. Load Specific Version (Editor Only)

```bash
curl "http://localhost:8000/load.php?id=YOUR_EDITOR_ID_HERE&version=1"
```

---

## Security Testing

### Test 1: Save with only editor_id (should fail)

```bash
curl -X POST http://localhost:8000/save.php \
  -H "Content-Type: application/json" \
  -d '{
    "editor_id": "YOUR_EDITOR_ID_HERE",
    "player_id": "WRONG_ID",
    "map_data": {"mapName": "Test"}
  }'
```

**Expected:** Error response - "Invalid credentials"

### Test 2: Player trying to load specific version (should fail)

```bash
curl "http://localhost:8000/load.php?id=YOUR_PLAYER_ID_HERE&version=1"
```

**Expected:** Error response - "Only editor can access specific versions"

---

## Troubleshooting

### Error: "Database connection failed"
- Check MySQL is running: `sudo systemctl status mysql`
- Verify credentials in `config.php`
- Check database exists: `mysql -u root -p -e "SHOW DATABASES;"`

### Error: "Table doesn't exist"
- Run schema.sql: `mysql -u root -p dnd_maps < schema.sql`

### CORS errors from Unity WebGL
- Check `CORS_ORIGIN` in `config.php`
- Make sure headers are being sent (check browser network tab)

### JSON errors
- Validate JSON at jsonlint.com
- Check PHP error log: `tail -f /var/log/apache2/error.log` or similar

---

## File Structure

```
server/
├── create.php          # Create new map
├── save.php            # Save map (requires both IDs)
├── load.php            # Load map
├── versions.php        # List versions
├── schema.sql          # Database schema
├── config.php          # Configuration
├── README.md           # This file
└── includes/
    ├── db.php          # Database connection
    └── utils.php       # Helper functions
```

---

## Next Steps

1. Test all endpoints locally
2. Integrate with Unity client
3. Deploy to production server
4. Update BASE_URL in config.php for production
5. Secure MySQL with proper password
6. Consider HTTPS for production (recommended but not required)
