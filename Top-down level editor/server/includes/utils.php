<?php
/**
 * Utility functions for map server
 */

/**
 * Generate a random access ID
 * @param int $length Length of ID (default 32)
 * @return string Random alphanumeric ID
 */
function generateAccessId($length = 32) {
    $characters = '0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ';
    $id = '';
    $max = strlen($characters) - 1;

    for ($i = 0; $i < $length; $i++) {
        $id .= $characters[random_int(0, $max)];
    }

    return $id;
}

/**
 * Generate unique editor and player IDs
 * @param mysqli $db Database connection
 * @return array ['editor' => string, 'player' => string]
 */
function generateUniqueIds($db) {
    $maxAttempts = 10;
    $attempts = 0;

    do {
        $editorId = generateAccessId(32);
        $playerId = generateAccessId(32);

        // Verify uniqueness
        $stmt = $db->prepare("SELECT COUNT(*) FROM maps WHERE editor_id = ? OR player_id = ? OR editor_id = ? OR player_id = ?");
        $stmt->bind_param("ssss", $editorId, $editorId, $playerId, $playerId);
        $stmt->execute();
        $stmt->bind_result($count);
        $stmt->fetch();
        $stmt->close();

        $exists = $count > 0;
        $attempts++;

        if ($attempts >= $maxAttempts) {
            error_log("Failed to generate unique IDs after $maxAttempts attempts");
            return null;
        }

    } while ($exists);

    return ['editor' => $editorId, 'player' => $playerId];
}

/**
 * Validate JSON string
 * @param string $json JSON string to validate
 * @return bool True if valid JSON
 */
function isValidJson($json) {
    if (empty($json)) {
        return false;
    }

    json_decode($json);
    return json_last_error() === JSON_ERROR_NONE;
}

/**
 * Send JSON response and exit
 * @param array $data Response data
 * @param int $httpCode HTTP response code
 */
function sendJsonResponse($data, $httpCode = 200) {
    http_response_code($httpCode);
    echo json_encode($data);
    exit();
}

/**
 * Send error response and exit
 * @param string $message Error message
 * @param int $httpCode HTTP response code
 */
function sendError($message, $httpCode = 400) {
    sendJsonResponse([
        'success' => false,
        'error' => $message
    ], $httpCode);
}
?>
