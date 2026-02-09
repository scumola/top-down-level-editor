Shader "Custom/GridShader"
{
    Properties
    {
        _BaseColor ("Background Color", Color) = (1, 1, 1, 1)
        _GridColor ("Grid Line Color", Color) = (0.7, 0.8, 1, 0.3)
        _GridSize ("Grid Cell Size", Float) = 1.0
        _LineWidth ("Line Width", Range(0.01, 0.1)) = 0.02
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "GridPass"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _GridColor;
                float _GridSize;
                float _LineWidth;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.fogFactor = 0; // No fog for now
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Calculate grid coordinates
                float2 gridUV = IN.uv / _GridSize;

                // Get fractional part for grid lines
                float2 gridFrac = frac(gridUV);

                // Calculate distance to nearest grid line (0 or 1)
                float2 distToLine = min(gridFrac, 1.0 - gridFrac);

                // Create grid line mask
                float gridLine = 1.0 - smoothstep(0.0, _LineWidth, min(distToLine.x, distToLine.y));

                // Blend between background and grid line color
                half4 color = lerp(_BaseColor, _GridColor, gridLine * _GridColor.a);

                return color;
            }
            ENDHLSL
        }
    }

    // Fallback for non-URP
    Fallback "Unlit/Color"
}
