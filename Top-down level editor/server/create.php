<?php
/**
 * Create New Map Endpoint
 * POST /create.php
 *
 * Creates a new map with unique editor and player IDs
 * Returns both IDs and full URLs for accessing the map
 */

require_once __DIR__ . '/includes/db.php';
require_once __DIR__ . '/includes/utils.php';

// Only allow POST requests
if ($_SERVER['REQUEST_METHOD'] !== 'POST') {
    sendError('Method not allowed. Use POST.', 405);
}

// Get database connection
$db = getDbConnection();

// Generate unique IDs
$ids = generateUniqueIds($db);
if ($ids === null) {
    sendError('Failed to generate unique IDs. Please try again.', 500);
}

$editorId = $ids['editor'];
$playerId = $ids['player'];

// Insert into database
$stmt = $db->prepare("INSERT INTO maps (editor_id, player_id) VALUES (?, ?)");
$stmt->bind_param("ss", $editorId, $playerId);

if (!$stmt->execute()) {
    error_log("Failed to insert map: " . $stmt->error);
    sendError('Failed to create map', 500);
}

$stmt->close();

// Build response
$response = [
    'success' => true,
    'editor_id' => $editorId,
    'player_id' => $playerId,
    'editor_url' => BASE_URL . '/editor.html?map=' . $editorId,
    'player_url' => BASE_URL . '/player.html?map=' . $playerId
];

sendJsonResponse($response);
?>
