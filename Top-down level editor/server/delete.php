<?php
/**
 * Delete Map Endpoint (Soft Delete)
 * POST /delete.php
 * {
 *   "editor_id": "abc123",
 *   "player_id": "xyz789"
 * }
 *
 * Marks a map as deleted (doesn't actually delete from database)
 * Allows for recovery if needed
 */

require_once __DIR__ . '/includes/db.php';
require_once __DIR__ . '/includes/utils.php';

header('Content-Type: application/json');
header('Access-Control-Allow-Origin: *');
header('Access-Control-Allow-Methods: POST, OPTIONS');
header('Access-Control-Allow-Headers: Content-Type');

// Handle preflight OPTIONS request
if ($_SERVER['REQUEST_METHOD'] === 'OPTIONS') {
    http_response_code(200);
    exit;
}

// Only allow POST
if ($_SERVER['REQUEST_METHOD'] !== 'POST') {
    sendError('Method not allowed', 405);
}

// Get request body
$json = file_get_contents('php://input');
$data = json_decode($json, true);

if (!$data) {
    sendError('Invalid JSON');
}

// Validate required fields
$editorId = $data['editor_id'] ?? '';
$playerId = $data['player_id'] ?? '';

if (empty($editorId) || empty($playerId)) {
    sendError('Missing required fields: editor_id and player_id');
}

try {
    $db = getDbConnection();

    // Verify both IDs match and map exists
    $stmt = $db->prepare("SELECT id, deleted FROM maps WHERE editor_id = ? AND player_id = ?");
    $stmt->bind_param("ss", $editorId, $playerId);
    $stmt->execute();
    $stmt->bind_result($mapId, $deleted);
    $stmt->fetch();
    $stmt->close();

    if (!$mapId) {
        sendError('Map not found or IDs do not match', 404);
    }

    if ($deleted == 1) {
        sendError('Map is already deleted', 400);
    }

    // Soft delete: mark as deleted, set timestamp
    $stmt = $db->prepare("UPDATE maps SET deleted = 1, deleted_at = NOW() WHERE editor_id = ? AND player_id = ?");
    $stmt->bind_param("ss", $editorId, $playerId);
    $stmt->execute();
    $stmt->close();

    // Log the deletion
    error_log("Map soft-deleted: editor_id=$editorId, player_id=$playerId");

    // Send success response
    echo json_encode([
        'success' => true,
        'message' => 'Map deleted successfully',
        'editor_id' => $editorId,
        'player_id' => $playerId
    ]);

} catch (Exception $e) {
    error_log("Database error in delete.php: " . $e->getMessage());
    sendError('Database error: ' . $e->getMessage(), 500);
}
?>
