Shader "RiftHunter/ArenaFloorNeonGrid"
{
    Properties
    {
        [HDR] _BaseColor ("Base Color", Color) = (0.045, 0.055, 0.095, 1)
        [HDR] _AccentColor ("Grid Glow", Color) = (0.08, 0.92, 1.05, 1)
        [HDR] _MajorColor ("Major Lines", Color) = (0.35, 0.98, 1.15, 1)
        _CellSize ("Cell Size (world)", Float) = 2
        _LineWidth ("Line Width", Range(0.02, 0.55)) = 0.12
        _MajorEvery ("Major Line Every N Cells", Float) = 4
        _MajorBoost ("Major Line Boost", Range(0, 3)) = 1.25
        _ArenaRadius ("Arena Radius (fade)", Float) = 26
        _EdgeBoost ("Edge Grid Boost", Range(0, 2)) = 0.65
        _PulseSpeed ("Pulse Speed", Float) = 0.45
        _PulseStrength ("Pulse Strength", Range(0, 0.5)) = 0.12
        _AmbientLift ("Ambient Fill", Range(0, 0.45)) = 0.12
        _DiffuseFloor ("Base Brightness", Range(0.15, 0.75)) = 0.48
        _GlowMul ("Glow Intensity", Range(0.5, 10)) = 4.5
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "UniversalMaterialType" = "Unlit"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardArenaFloor"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _AccentColor;
                float4 _MajorColor;
                float _CellSize;
                float _LineWidth;
                float _MajorEvery;
                float _MajorBoost;
                float _ArenaRadius;
                float _EdgeBoost;
                float _PulseSpeed;
                float _PulseStrength;
                float _AmbientLift;
                float _DiffuseFloor;
                float _GlowMul;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                output.positionWS = ws;
                output.positionCS = TransformWorldToHClip(ws);
                return output;
            }

            float AxisBand(float coord, float cellSize, float width)
            {
                const float PI = 3.14159265;
                float k = PI / max(cellSize, 1e-3);
                float s = abs(sin(coord * k));
                float w = max(width, 1e-3);
                return saturate(1.0 - smoothstep(0.0, w, s));
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 xz = input.positionWS.xz;

                float vx = AxisBand(xz.x, _CellSize, _LineWidth);
                float hz = AxisBand(xz.y, _CellSize, _LineWidth);
                float fine = max(vx, hz);

                float majorSpacing = max(_CellSize * max(_MajorEvery, 1.0), 0.01);
                float mvx = AxisBand(xz.x, majorSpacing, _LineWidth * 1.28);
                float mhz = AxisBand(xz.y, majorSpacing, _LineWidth * 1.28);
                float major = max(mvx, mhz);

                float edge = saturate(length(xz) / max(_ArenaRadius, 1e-3));
                float pulse = sin(_Time.y * _PulseSpeed) * _PulseStrength + 1.0;

                float3 glow = (_AccentColor.rgb * fine + _MajorColor.rgb * major * 0.88) * pulse;
                glow *= _GlowMul;

                float floorMul = saturate(_AmbientLift + _DiffuseFloor);
                float3 baseTint = _BaseColor.rgb * floorMul;

                return float4(baseTint + glow, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
