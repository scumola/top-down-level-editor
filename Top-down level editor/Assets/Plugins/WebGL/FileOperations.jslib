/**
 * WebGL JavaScript Plugin for File Upload/Download Operations
 * Provides browser file picker and download functionality
 */

mergeInto(LibraryManager, {
    /**
     * Downloads a file with the given filename and text content
     * @param {string} filenamePtr - Pointer to filename string
     * @param {string} contentPtr - Pointer to file content string
     */
    DownloadTextFile: function(filenamePtr, contentPtr) {
        var filename = UTF8ToString(filenamePtr);
        var content = UTF8ToString(contentPtr);

        // Create a blob from the content
        var blob = new Blob([content], { type: 'application/json' });

        // Create a temporary download link
        var link = document.createElement('a');
        link.href = URL.createObjectURL(blob);
        link.download = filename;

        // Trigger download
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);

        // Clean up the URL object
        URL.revokeObjectURL(link.href);

        console.log('File downloaded: ' + filename);
    },

    /**
     * Opens a file picker and reads the selected text file
     * Calls back to Unity with the file content
     * @param {string} gameObjectNamePtr - Pointer to GameObject name string
     * @param {string} callbackMethodNamePtr - Pointer to callback method name string
     * @param {string} acceptTypesPtr - Pointer to accepted file types (e.g., ".json")
     */
    UploadTextFile: function(gameObjectNamePtr, callbackMethodNamePtr, acceptTypesPtr) {
        var gameObjectName = UTF8ToString(gameObjectNamePtr);
        var callbackMethodName = UTF8ToString(callbackMethodNamePtr);
        var acceptTypes = UTF8ToString(acceptTypesPtr);

        // Create a temporary file input
        var fileInput = document.createElement('input');
        fileInput.type = 'file';
        fileInput.accept = acceptTypes;
        fileInput.style.display = 'none';

        fileInput.onchange = function(event) {
            var file = event.target.files[0];
            if (file) {
                var reader = new FileReader();

                reader.onload = function(e) {
                    var content = e.target.result;

                    // Send content back to Unity
                    try {
                        SendMessage(gameObjectName, callbackMethodName, content);
                        console.log('File uploaded: ' + file.name + ' (' + content.length + ' bytes)');
                    } catch (error) {
                        console.error('Error sending file content to Unity: ' + error);
                    }
                };

                reader.onerror = function(e) {
                    console.error('Error reading file: ' + e);
                    SendMessage(gameObjectName, callbackMethodName, '{"error": "Failed to read file"}');
                };

                reader.readAsText(file);
            }

            // Clean up
            document.body.removeChild(fileInput);
        };

        // Trigger file picker
        document.body.appendChild(fileInput);
        fileInput.click();
    },

    /**
     * Opens a file picker for image files and returns the selected file as a data URL
     * Calls back to Unity with the image data URL
     * @param {string} gameObjectNamePtr - Pointer to GameObject name string
     * @param {string} callbackMethodNamePtr - Pointer to callback method name string
     */
    UploadImageFile: function(gameObjectNamePtr, callbackMethodNamePtr) {
        var gameObjectName = UTF8ToString(gameObjectNamePtr);
        var callbackMethodName = UTF8ToString(callbackMethodNamePtr);

        // Create a temporary file input
        var fileInput = document.createElement('input');
        fileInput.type = 'file';
        fileInput.accept = 'image/*';
        fileInput.style.display = 'none';

        fileInput.onchange = function(event) {
            var file = event.target.files[0];
            if (file) {
                var reader = new FileReader();

                reader.onload = function(e) {
                    var dataUrl = e.target.result;

                    // Send data URL back to Unity
                    try {
                        SendMessage(gameObjectName, callbackMethodName, dataUrl);
                        console.log('Image uploaded: ' + file.name);
                    } catch (error) {
                        console.error('Error sending image to Unity: ' + error);
                    }
                };

                reader.onerror = function(e) {
                    console.error('Error reading image: ' + e);
                    SendMessage(gameObjectName, callbackMethodName, '{"error": "Failed to read image"}');
                };

                reader.readAsDataURL(file);
            }

            // Clean up
            document.body.removeChild(fileInput);
        };

        // Trigger file picker
        document.body.appendChild(fileInput);
        fileInput.click();
    },

    /**
     * Copies text to the system clipboard
     * @param {string} textPtr - Pointer to text string to copy
     */
    CopyToClipboard: function(textPtr) {
        var text = UTF8ToString(textPtr);

        if (navigator.clipboard && navigator.clipboard.writeText) {
            navigator.clipboard.writeText(text).then(function() {
                console.log('Text copied to clipboard');
            }).catch(function(err) {
                console.error('Failed to copy text: ' + err);
            });
        } else {
            // Fallback for older browsers
            var textArea = document.createElement('textarea');
            textArea.value = text;
            textArea.style.position = 'fixed';
            textArea.style.top = '0';
            textArea.style.left = '0';
            textArea.style.opacity = '0';
            document.body.appendChild(textArea);
            textArea.focus();
            textArea.select();

            try {
                document.execCommand('copy');
                console.log('Text copied to clipboard (fallback)');
            } catch (err) {
                console.error('Failed to copy text (fallback): ' + err);
            }

            document.body.removeChild(textArea);
        }
    }
});
