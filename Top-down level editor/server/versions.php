<?php
/**
 * List Versions Endpoint
 * GET /versions.php?id=<editor_id or player_id>
 *
 * Returns list of all available versions for a map
 * Works with both editor_id and player_id
 */

require_once __DIR__ . '/includes/db.php';
require_once __DIR__ . '/includes/utils.php';

// Only allow GET requests
if ($_SERVER['REQUEST_METHOD'] !== 'GET') {
    sendError('Method not allowed. Use GET.', 405);
}

// Get parameters
$id = $_GET['id'] ?? '';

if (empty($id)) {
    sendError('Missing required parameter: id');
}

// Get database connection
$db = getDbConnection();

// Find map by editor_id or player_id
$stmt = $db->prepare("SELECT id FROM maps WHERE editor_id = ? OR player_id = ?");
$stmt->bind_param("ss", $id, $id);
$stmt->execute();
$stmt->bind_result($mapId);
$stmt->fetch();
$stmt->close();

if (!$mapId) {
    sendError('Map not found', 404);
}

// Get all versions
$stmt = $db->prepare("SELECT version_number, created_at FROM map_versions WHERE map_id = ? ORDER BY version_number DESC");
$stmt->bind_param("i", $mapId);
$stmt->execute();
$stmt->bind_result($versionNumber, $createdAt);

$versions = [];
while ($stmt->fetch()) {
    $versions[] = [
        'version' => $versionNumber,
        'created_at' => $createdAt
    ];
}

$stmt->close();

sendJsonResponse([
    'success' => true,
    'versions' => $versions
]);
?>
