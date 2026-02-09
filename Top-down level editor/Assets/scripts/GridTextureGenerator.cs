using UnityEngine;

/// <summary>
/// Generates grid textures procedurally for square and hexagon grids
/// </summary>
public static class GridTextureGenerator
{
    /// <summary>
    /// Creates a square grid texture
    /// </summary>
    public static Texture2D CreateSquareGridTexture(int cellSize, int lineThickness, Color lineColor, Color bgColor)
    {
        int texSize = cellSize;
        Texture2D texture = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point; // Crisp lines
        texture.wrapMode = TextureWrapMode.Repeat;

        for (int y = 0; y < texSize; y++)
        {
            for (int x = 0; x < texSize; x++)
            {
                // Draw lines on edges
                if (x < lineThickness || y < lineThickness)
                {
                    texture.SetPixel(x, y, lineColor);
                }
                else
                {
                    texture.SetPixel(x, y, bgColor);
                }
            }
        }

        texture.Apply();
        return texture;
    }

    /// <summary>
    /// Creates a hexagon grid texture (pointy-top)
    /// </summary>
    public static Texture2D CreateHexGridTexture(int cellSize, int lineThickness, Color lineColor, Color bgColor)
    {
        // Pointy-top hexagon dimensions
        float sqrt3 = Mathf.Sqrt(3f);
        int hexWidth = Mathf.RoundToInt(cellSize * sqrt3);
        int hexHeight = cellSize * 2;

        // Texture size needs to cover 2 hexagons (to capture the offset pattern)
        int texWidth = hexWidth * 2;
        int texHeight = Mathf.RoundToInt(hexHeight * 1.5f);

        Texture2D texture = new Texture2D(texWidth, texHeight, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Repeat;

        // Fill with background
        for (int y = 0; y < texHeight; y++)
        {
            for (int x = 0; x < texWidth; x++)
            {
                texture.SetPixel(x, y, bgColor);
            }
        }

        // Draw two hexagons (one at origin, one offset)
        DrawPointyTopHex(texture, hexWidth / 2, hexHeight / 2, cellSize, lineThickness, lineColor);
        DrawPointyTopHex(texture, hexWidth + hexWidth / 2, hexHeight, cellSize, lineThickness, lineColor);

        texture.Apply();
        return texture;
    }

    /// <summary>
    /// Draws a single pointy-top hexagon on the texture
    /// </summary>
    private static void DrawPointyTopHex(Texture2D texture, int centerX, int centerY, int radius, int thickness, Color color)
    {
        // Pointy-top hexagon has 6 vertices
        // Angles: -90, -30, 30, 90, 150, 210 degrees
        Vector2[] vertices = new Vector2[6];
        for (int i = 0; i < 6; i++)
        {
            float angle = (60f * i - 90f) * Mathf.Deg2Rad;
            vertices[i] = new Vector2(
                centerX + radius * Mathf.Cos(angle),
                centerY + radius * Mathf.Sin(angle)
            );
        }

        // Draw lines between vertices
        for (int i = 0; i < 6; i++)
        {
            Vector2 start = vertices[i];
            Vector2 end = vertices[(i + 1) % 6];
            DrawThickLine(texture, start, end, thickness, color);
        }
    }

    /// <summary>
    /// Draws a thick line on a texture using Bresenham's algorithm
    /// </summary>
    private static void DrawThickLine(Texture2D texture, Vector2 start, Vector2 end, int thickness, Color color)
    {
        int x0 = Mathf.RoundToInt(start.x);
        int y0 = Mathf.RoundToInt(start.y);
        int x1 = Mathf.RoundToInt(end.x);
        int y1 = Mathf.RoundToInt(end.y);

        int dx = Mathf.Abs(x1 - x0);
        int dy = Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;

        while (true)
        {
            // Draw thick point
            for (int ty = -thickness / 2; ty <= thickness / 2; ty++)
            {
                for (int tx = -thickness / 2; tx <= thickness / 2; tx++)
                {
                    int px = x0 + tx;
                    int py = y0 + ty;
                    if (px >= 0 && px < texture.width && py >= 0 && py < texture.height)
                    {
                        texture.SetPixel(px, py, color);
                    }
                }
            }

            if (x0 == x1 && y0 == y1) break;

            int e2 = 2 * err;
            if (e2 > -dy)
            {
                err -= dy;
                x0 += sx;
            }
            if (e2 < dx)
            {
                err += dx;
                y0 += sy;
            }
        }
    }
}
