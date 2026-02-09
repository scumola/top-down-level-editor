<?php
/**
 * Database connection handler
 */

require_once __DIR__ . '/../config.php';

/**
 * Get database connection
 * @return mysqli Database connection
 */
function getDbConnection() {
    static $connection = null;

    if ($connection === null) {
        $connection = new mysqli(DB_HOST, DB_USER, DB_PASS, DB_NAME);

        if ($connection->connect_error) {
            error_log("Database connection failed: " . $connection->connect_error);
            die(json_encode([
                'success' => false,
                'error' => 'Database connection failed'
            ]));
        }

        // Set charset to UTF-8
        $connection->set_charset('utf8mb4');
    }

    return $connection;
}

/**
 * Close database connection
 */
function closeDbConnection() {
    global $connection;
    if ($connection !== null) {
        $connection->close();
        $connection = null;
    }
}
?>
