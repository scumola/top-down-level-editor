-- D&D Map Server Database Schema
-- Run this script to create the database and tables

-- Create database (if you haven't already)
-- CREATE DATABASE dnd_maps;
-- USE dnd_maps;

-- Table: maps
-- Stores map metadata with editor and player access IDs
CREATE TABLE IF NOT EXISTS maps (
    id INT AUTO_INCREMENT PRIMARY KEY,
    editor_id VARCHAR(32) UNIQUE NOT NULL,
    player_id VARCHAR(32) UNIQUE NOT NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_editor_id (editor_id),
    INDEX idx_player_id (player_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Table: map_versions
-- Stores map data as JSON BLOB with version history
CREATE TABLE IF NOT EXISTS map_versions (
    id INT AUTO_INCREMENT PRIMARY KEY,
    map_id INT NOT NULL,
    version_number INT NOT NULL,
    map_data LONGBLOB NOT NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (map_id) REFERENCES maps(id) ON DELETE CASCADE,
    UNIQUE KEY unique_map_version (map_id, version_number),
    INDEX idx_map_id (map_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Display tables
SHOW TABLES;
