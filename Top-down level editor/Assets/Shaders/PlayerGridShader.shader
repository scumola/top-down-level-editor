Shader "Custom/PlayerGridShader"
{
    Properties
    {
        _GridSize ("Grid Size", Float) = 1.0
        _LineWidth ("Line Width", Range(0.01, 0.2)) = 0.05
        _GridColor ("Grid Color", Color) = (0, 1, 0, 0.6)
        _IsHex ("Is Hexagon", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+100"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        LOD 100

        // Standard alpha blending (visible on most backgrounds)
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
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float3 worldPos : TEXCOORD1;
            };

            float _GridSize;
            float _LineWidth;
            float4 _GridColor;
            float _IsHex;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // Square grid calculation
            float drawSquareGrid(float2 pos, float size, float lineWidth)
            {
                float2 grid = frac(pos / size);
                float2 gridLine = smoothstep(lineWidth, 0.0, grid) + smoothstep(1.0 - lineWidth, 1.0, grid);
                return max(gridLine.x, gridLine.y);
            }

            // Hexagon grid calculation (simplified)
            float drawHexGrid(float2 pos, float size, float lineWidth)
            {
                // Hexagonal grid using a simple approximation
                float2 p = pos / size;

                // Create hexagonal pattern using three overlapping diagonal grids
                float2 p1 = frac(p);
                float2 p2 = frac(p + float2(0.5, 0.866));
                float2 p3 = frac(p + float2(0.5, -0.866));

                float d1 = min(p1.x, 1.0 - p1.x);
                float d2 = min(p2.x, 1.0 - p2.x);
                float d3 = min(p3.x, 1.0 - p3.x);

                float d = min(min(d1, d2), d3);

                return smoothstep(0.0, lineWidth * 2.0, d);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 worldXZ = i.worldPos.xz;

                float gridValue;
                if (_IsHex > 0.5)
                {
                    gridValue = 1.0 - drawHexGrid(worldXZ, _GridSize, _LineWidth);
                }
                else
                {
                    gridValue = drawSquareGrid(worldXZ, _GridSize, _LineWidth);
                }

                // Apply grid color with alpha
                fixed4 col = _GridColor;
                col.a *= gridValue;

                // Discard fully transparent pixels
                if (col.a < 0.01)
                    discard;

                return col;
            }
            ENDCG
        }
    }

    // Fallback for WebGL - use simpler shader
    Fallback "Unlit/Transparent"
}
