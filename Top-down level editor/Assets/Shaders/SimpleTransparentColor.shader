Shader "Custom/SimpleTransparentColor"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,0.5)
        _GridSize ("Grid Size", Float) = 1.0
        _LineWidth ("Line Width", Range(0.01, 0.2)) = 0.05
        _IsHex ("Is Hexagon", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "IgnoreProjector"="True"
        }

        LOD 100

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 worldPos : TEXCOORD0;
            };

            fixed4 _Color;
            float _GridSize;
            float _LineWidth;
            float _IsHex;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // Draw square grid
            float drawSquareGrid(float2 pos, float size, float lineWidth)
            {
                float2 grid = abs(frac(pos / size - 0.5) - 0.5) / fwidth(pos / size);
                float dist = min(grid.x, grid.y);
                return 1.0 - saturate(dist - lineWidth * size);
            }

            // Draw hexagon grid (pointy-top orientation)
            float drawHexGrid(float2 pos, float size, float lineWidth)
            {
                const float sqrt3 = 1.732050808;

                // Scale position
                pos = pos / size;

                // Pointy-top hexagon layout:
                // Hexagons are arranged in columns
                // Width between column centers: sqrt(3)
                // Height between row centers: 1.5
                // Every other column shifts up by 0.75

                float hexWidth = sqrt3;   // Horizontal distance between hex centers
                float hexHeight = 1.5;    // Vertical distance between hex centers in same column

                // Find column
                float col = pos.x / hexWidth;
                float colInt = round(col);

                // Find row (with column offset)
                float colParity = colInt - 2.0 * floor(colInt * 0.5); // 0 or 1
                float rowOffset = colParity * 0.75;
                float row = (pos.y - rowOffset) / hexHeight;
                float rowInt = round(row);

                // Check this hex and neighbors
                float minDist = 999.0;

                for (int dx = -1; dx <= 1; dx++) {
                    for (int dy = -1; dy <= 1; dy++) {
                        float testCol = colInt + float(dx);
                        float testColParity = testCol - 2.0 * floor(testCol * 0.5);
                        float testRowOffset = testColParity * 0.75;
                        float testRow = rowInt + float(dy);

                        float2 hexCenter = float2(
                            testCol * hexWidth,
                            testRow * hexHeight + testRowOffset
                        );

                        float2 diff = pos - hexCenter;
                        float x = abs(diff.x);
                        float y = abs(diff.y);

                        // Pointy-top hexagon distance formula
                        // A pointy-top hex has 6 edges forming 3 pairs of parallel lines
                        float d = max(
                            max(
                                sqrt3 * 0.5 * x + 0.5 * y,  // Upper-right edge
                                sqrt3 * 0.5 * x - 0.5 * y   // Lower-right edge
                            ),
                            y  // Top/bottom edges
                        );

                        // Hex has circumradius = 1.0
                        float edgeDist = abs(d - 1.0);
                        minDist = min(minDist, edgeDist);
                    }
                }

                // Create thin line at edges
                return smoothstep(lineWidth * 2.0, 0.0, minDist);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 worldXZ = i.worldPos.xz;

                float gridIntensity;
                if (_IsHex > 0.5)
                {
                    gridIntensity = drawHexGrid(worldXZ, _GridSize, _LineWidth);
                }
                else
                {
                    gridIntensity = drawSquareGrid(worldXZ, _GridSize, _LineWidth);
                }

                // Only show grid lines, not solid overlay
                // Make the base almost transparent, but grid lines more visible
                fixed4 col = _Color;

                // Reduce base transparency to almost nothing
                col.a = _Color.a * 0.2; // Only 20% of base color shows

                // Add grid lines with higher visibility
                col.a = col.a + gridIntensity * 0.8;

                // Make grid lines brighter
                if (gridIntensity > 0.1)
                {
                    col.rgb = lerp(col.rgb, float3(1, 1, 1), gridIntensity * 0.3);
                }

                return col;
            }
            ENDCG
        }
    }

    Fallback "Unlit/Transparent"
}
