# D&D Tabletop Map Editor

A web-based top-down map display tool built in Unity 6 (WebGL) for D&D tabletops with built-in HDTVs. Dungeon masters can create and display dynamic tactical maps with PNG images in real-time during gameplay.

## Features

- **Image Placement**: Drag-and-drop PNG images with random rotation and scale variation
- **Direct Manipulation**: Click-and-drag to move, scale, rotate, and layer images
- **Grid Overlay**: Square and hexagon grid overlays (texture-based for WebGL compatibility)
- **Editor/Player Modes**: Full editing mode for DMs, read-only display mode for players
- **Save/Load**: Maps saved as JSON, with optional MySQL backend for persistence
- **Image Libraries**: Load image collections from URLs via JSON manifests
- **Camera Controls**: WASD movement, mouse wheel zoom, touch/pinch support

## Controls

| Key | Action |
|-----|--------|
| WASD | Pan camera |
| Mouse Wheel | Zoom |
| Click + Drag | Move selected image |
| Delete | Remove selected image |
| C | Duplicate image |
| Tab | Toggle Editor/Player mode |

## Architecture

- **Unity WebGL Frontend**: 27 C# scripts handling UI, rendering, and interaction
- **PHP/MySQL Backend**: REST API for map CRUD operations and version management

## Server Setup

1. Copy `server/config.php.example` to `server/config.php`
2. Update database credentials
3. Run `server/schema.sql` to create tables
4. Deploy PHP files to your web server

## Requirements

- Unity 6 (6000.2.10f1+) with URP
- PHP 7.4+ and MySQL (for backend)
- Modern web browser (for WebGL frontend)

## License

MIT
