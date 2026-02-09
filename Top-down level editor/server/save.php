<?php
/**
 * Save Map Endpoint
 * POST /save.php
 *
 * Saves map data (requires BOTH editor_id and player_id for security)
 * Creates a new version and keeps only the last 10 versions
 *
 * Request body:
 * {
 *   "editor_id": "...",
 *   "player_id": "...",
 *   "map_data": {...}
 * }
 */

require_once __DIR__ . '/includes/db.php';
require_once __DIR__ . '/includes/utils.php';

// Only allow POST requests
if ($_SERVER['REQUEST_METHOD'] !== 'POST') {
    sendError('Method not allowed. Use POST.', 405);
}

// Get JSON input
$input = file_get_contents('php://input');
$data = json_decode($input, true);

if ($data === null) {
    sendError('Invalid JSON in request body');
}

// Validate required fields
if (empty($data['editor_id']) || empty($data['player_id']) || !isset($data['map_data'])) {
    sendError('Missing required fields: editor_id, player_id, map_data');
}

$editorId = $data['editor_id'];
$playerId = $data['player_id'];
$mapData = json_encode($data['map_data']);

// Validate map data size (max 10MB)
if (strlen($mapData) > 10 * 1024 * 1024) {
    sendError('Map data too large (max 10MB)');
}

// Validate JSON format
if (!isValidJson($mapData)) {
    sendError('Invalid map data format');
}

// Get database connection
$db = getDbConnection();

// CRITICAL SECURITY: Verify BOTH IDs belong to the same map
$stmt = $db->prepare("SELECT id FROM maps WHERE editor_id = ? AND player_id = ?");
$stmt->bind_param("ss", $editorId, $playerId);
$stmt->execute();
$stmt->bind_result($mapId);
$stmt->fetch();
$stmt->close();

if (!$mapId) {
    sendError('Invalid credentials. Both editor_id and player_id are required.', 403);
}

// Get next version number
$stmt = $db->prepare("SELECT MAX(version_number) FROM map_versions WHERE map_id = ?");
$stmt->bind_param("i", $mapId);
$stmt->execute();
$stmt->bind_result($maxVersion);
$stmt->fetch();
$stmt->close();

$newVersion = ($maxVersion ?: 0) + 1;

// Save new version
$stmt = $db->prepare("INSERT INTO map_versions (map_id, version_number, map_data) VALUES (?, ?, ?)");
$stmt->bind_param("iis", $mapId, $newVersion, $mapData);

if (!$stmt->execute()) {
    error_log("Failed to save map version: " . $stmt->error);
    sendError('Failed to save map', 500);
}

$stmt->close();

// Delete old versions (keep last 10)
if ($newVersion > 10) {
    $keepAfterVersion = $newVersion - 10;
    $stmt = $db->prepare("DELETE FROM map_versions WHERE map_id = ? AND version_number < ?");
    $stmt->bind_param("ii", $mapId, $keepAfterVersion);
    $stmt->execute();
    $stmt->close();
}

// Success response
sendJsonResponse([
    'success' => true,
    'version' => $newVersion,
    'message' => 'Map saved successfully'
]);
?>
