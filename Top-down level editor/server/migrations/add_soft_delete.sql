-- Migration: Add soft delete columns to maps table
-- Run this if your maps table doesn't have deleted/deleted_at columns

ALTER TABLE maps
ADD COLUMN deleted TINYINT(1) DEFAULT 0,
ADD COLUMN deleted_at DATETIME NULL;

-- Add index for faster queries excluding deleted maps
CREATE INDEX idx_maps_deleted ON maps(deleted);

-- Optional: Update load.php to exclude deleted maps by default
-- SELECT ... FROM maps WHERE deleted = 0 ...
