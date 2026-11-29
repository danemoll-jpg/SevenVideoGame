// QF45 (5 / 6): a live picture on an old CRT - Tunneler's screens (Chapter 1, Europa) and the pictures on his terminals.
// Unlit: scanlines, a slow roll bar, a little noise, a soft vignette and a thin haze. _EmissionColor.r adds brightness (the
// directors' Glow(renderer, v) and ConsoleGlow drive it). Strictly monochrome: output is always (v, v, v).
Shader "Seven/ScreenFeed"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "black" {}
        _Bright ("Brightness", Float) = 0.8
        _Scan ("Scanlines over the height", Float) = 110
        _Vignette ("Vignette", Range(0,1)) = 0.55
        _Haze ("Haze", Range(0,0.5)) = 0
        _EmissionColor ("Extra brightness (r)", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ScreenFeed"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _EmissionColor;
            float _Bright, _Scan, _Vignette, _Haze;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; return o; }
            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y;
                float3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                float g = dot(c, float3(0.2126, 0.7152, 0.0722));
                g = lerp(g, 0.35, _Haze);
                // the lines fade out where they would alias (far away / at a slant)
                float lines = i.uv.y * _Scan, keep = saturate(1.0 - fwidth(lines) * 1.6);
                g *= 1.0 - 0.28 * keep * (0.5 + 0.5 * cos(lines * 6.2831853));
                g *= 1.0 + 0.07 * smoothstep(0.12, 0.0, abs(frac(i.uv.y + t * 0.07) - 0.5));
                g += (Hash(floor(i.uv * float2(320, 220)) + floor(t * 12.0)) - 0.5) * 0.035 * keep;
                float2 d = i.uv * 2.0 - 1.0;
                g *= 1.0 - _Vignette * smoothstep(0.35, 1.6, dot(d, d));
                float v = max(g, 0.0) * (_Bright + _EmissionColor.r * 0.6);
                return half4(v, v, v, 1);
            }
            ENDHLSL
        }
    }
}
