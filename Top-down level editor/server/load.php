<?php
/**
 * Load Map Endpoint
 * GET /load.php?id=<editor_id or player_id>&version=<optional>
 *
 * Loads map data for the given ID
 * Determines mode (editor/player) based on which ID type is provided
 * Version parameter only works with editor_id
 */

// Enable gzip compression for large map data
ob_start("ob_gzhandler");

require_once __DIR__ . '/includes/db.php';
require_once __DIR__ . '/includes/utils.php';

// Only allow GET requests
if ($_SERVER['REQUEST_METHOD'] !== 'GET') {
    sendError('Method not allowed. Use GET.', 405);
}

// Get parameters
$id = $_GET['id'] ?? '';
$requestedVersion = isset($_GET['version']) ? (int)$_GET['version'] : null;

if (empty($id)) {
    sendError('Missing required parameter: id');
}

// Get database connection
$db = getDbConnection();

// Check if ID is editor_id or player_id (exclude soft-deleted maps)
$stmt = $db->prepare("SELECT id, editor_id, player_id FROM maps WHERE (editor_id = ? OR player_id = ?) AND deleted = 0");
$stmt->bind_param("ss", $id, $id);
$stmt->execute();
$stmt->bind_result($mapId, $editorId, $playerId);
$stmt->fetch();
$stmt->close();

if (!$mapId) {
    sendError('Map not found', 404);
}

// Determine mode
$mode = ($id === $editorId) ? 'editor' : 'player';

// If version requested but not in editor mode, deny
if ($requestedVersion !== null && $mode !== 'editor') {
    sendError('Only editor can access specific versions', 403);
}

// Get map data
if ($requestedVersion !== null) {
    // Load specific version (editor only)
    $stmt = $db->prepare("SELECT version_number, map_data FROM map_versions WHERE map_id = ? AND version_number = ?");
    $stmt->bind_param("ii", $mapId, $requestedVersion);
} else {
    // Load latest version
    $stmt = $db->prepare("SELECT version_number, map_data FROM map_versions WHERE map_id = ? ORDER BY version_number DESC LIMIT 1");
    $stmt->bind_param("i", $mapId);
}

$stmt->execute();
$stmt->bind_result($versionNumber, $mapDataBlob);
$stmt->fetch();
$stmt->close();

if (!$versionNumber) {
    sendError('No map data found', 404);
}

// Decode map data
$mapData = json_decode($mapDataBlob, true);
if ($mapData === null) {
    error_log("Failed to decode map data for map_id: $mapId");
    sendError('Failed to load map data', 500);
}

// If in editor mode, include both IDs in response
$response = [
    'success' => true,
    'mode' => $mode,
    'version' => $versionNumber,
    'map_data' => $mapData
];

if ($mode === 'editor') {
    $response['editor_id'] = $editorId;
    $response['player_id'] = $playerId;
}

sendJsonResponse($response);
?>
