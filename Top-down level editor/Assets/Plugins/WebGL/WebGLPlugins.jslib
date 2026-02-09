/**
 * WebGL JavaScript Plugin for D&D Map Editor
 * Provides file upload/download and clipboard functionality for WebGL builds
 */

mergeInto(LibraryManager.library, {

    /**
     * Downloads a text file to the user's computer
     * @param {string} filename - Name of the file to download
     * @param {string} content - Text content to download
     */
    DownloadTextFile: function(filename, content) {
        var filenameStr = UTF8ToString(filename);
        var contentStr = UTF8ToString(content);

        var blob = new Blob([contentStr], { type: 'text/plain' });
        var url = URL.createObjectURL(blob);

        var link = document.createElement('a');
        link.href = url;
        link.download = filenameStr;
        link.click();

        URL.revokeObjectURL(url);
    },

    /**
     * Downloads a file (alias for DownloadTextFile for compatibility)
     */
    DownloadFileJS: function(filename, content) {
        var filenameStr = UTF8ToString(filename);
        var contentStr = UTF8ToString(content);

        var blob = new Blob([contentStr], { type: 'application/octet-stream' });
        var url = URL.createObjectURL(blob);

        var link = document.createElement('a');
        link.href = url;
        link.download = filenameStr;
        link.click();

        URL.revokeObjectURL(url);
    },

    /**
     * Opens a file picker for text files and calls Unity callback
     * @param {string} gameObjectName - Name of Unity GameObject to receive callback
     * @param {string} callbackMethod - Name of Unity method to call
     */
    UploadTextFile: function(gameObjectName, callbackMethod) {
        var gameObjectNameStr = UTF8ToString(gameObjectName);
        var callbackMethodStr = UTF8ToString(callbackMethod);

        var input = document.createElement('input');
        input.type = 'file';
        input.accept = '.txt,.json';

        input.onchange = function(event) {
            var file = event.target.files[0];
            if (file) {
                var reader = new FileReader();
                reader.onload = function(e) {
                    var content = e.target.result;
                    // Send content back to Unity
                    SendMessage(gameObjectNameStr, callbackMethodStr, content);
                };
                reader.readAsText(file);
            }
        };

        input.click();
    },

    /**
     * Opens a file picker for any file type
     */
    UploadFile: function(gameObjectName, callbackMethod) {
        var gameObjectNameStr = UTF8ToString(gameObjectName);
        var callbackMethodStr = UTF8ToString(callbackMethod);

        var input = document.createElement('input');
        input.type = 'file';

        input.onchange = function(event) {
            var file = event.target.files[0];
            if (file) {
                var reader = new FileReader();
                reader.onload = function(e) {
                    var content = e.target.result;
                    SendMessage(gameObjectNameStr, callbackMethodStr, content);
                };
                reader.readAsText(file);
            }
        };

        input.click();
    },

    /**
     * Opens a file picker for image files
     * @param {string} gameObjectName - Name of Unity GameObject to receive callback
     * @param {string} callbackMethod - Name of Unity method to call
     */
    UploadImageFile: function(gameObjectName, callbackMethod) {
        var gameObjectNameStr = UTF8ToString(gameObjectName);
        var callbackMethodStr = UTF8ToString(callbackMethod);

        var input = document.createElement('input');
        input.type = 'file';
        input.accept = 'image/*';

        input.onchange = function(event) {
            var file = event.target.files[0];
            if (file) {
                var reader = new FileReader();
                reader.onload = function(e) {
                    var base64 = e.target.result;
                    // Send base64 image data back to Unity
                    SendMessage(gameObjectNameStr, callbackMethodStr, base64);
                };
                reader.readAsDataURL(file);
            }
        };

        input.click();
    },

    /**
     * Copies text to the system clipboard
     * @param {string} text - Text to copy to clipboard
     */
    CopyToClipboard: function(text) {
        var textStr = UTF8ToString(text);

        // Use modern Clipboard API if available
        if (navigator.clipboard && navigator.clipboard.writeText) {
            navigator.clipboard.writeText(textStr).then(function() {
                console.log('Text copied to clipboard');
            }).catch(function(err) {
                console.error('Failed to copy text: ', err);
            });
        } else {
            // Fallback for older browsers
            var textArea = document.createElement('textarea');
            textArea.value = textStr;
            textArea.style.position = 'fixed';
            textArea.style.top = '0';
            textArea.style.left = '0';
            textArea.style.opacity = '0';
            document.body.appendChild(textArea);
            textArea.focus();
            textArea.select();

            try {
                document.execCommand('copy');
                console.log('Text copied to clipboard');
            } catch (err) {
                console.error('Failed to copy text: ', err);
            }

            document.body.removeChild(textArea);
        }
    }

});
