// QF69 (23, Dan): letters carved into a wall (the finale chamber's world names, FinaleDirectorQF69.WallName).
// A lit, DEPTH-TESTED surface (ZTest LEqual: anything in front - 7, Panther, a pedestal - hides it, as the real wall would; the
// old TextMesh used the font's own text shader, which ignores depth and drew "THE MOON" over her). Blended by the texture's alpha
// (the letters and their bevels only); grey only. The texture holds the carved shading (Tools/Model/make_wall_names.py); the
// chamber's lights light it like the stone round it, plus a soft inner glow (_Glow) that follows its vision's light.
// Kept in Resources so the build always carries it (Shader.Find).
Shader "Seven/CarvedText"
{
    Properties
    {
        _BaseMap ("Carved letters (grey + alpha)", 2D) = "white" {}
        _BaseColor ("Stone tint", Color) = (0.72,0.72,0.72,1)
        _Glow ("Inner glow", Range(0,2)) = 0.18
        _Alpha ("Alpha", Range(0,1)) = 1
        _Smoothness ("Smoothness", Range(0,1)) = 0.2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Glow, _Alpha, _Smoothness;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            V Vert(A i)
            {
                V o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half a = tex.a * _Alpha;
                clip(a - 0.003);
                float3 n = dot(i.normalWS, i.normalWS) > 1e-12 ? normalize(i.normalWS) : GetWorldSpaceNormalizeViewDir(i.positionWS);
                half g = dot(tex.rgb * _BaseColor.rgb, half3(0.2126, 0.7152, 0.0722));

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = n;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = g.xxx;
                s.metallic = 0;
                s.smoothness = _Smoothness;
                s.occlusion = 1;
                s.alpha = 1;
                s.normalTS = half3(0, 0, 1);
                s.emission = (g * _Glow).xxx;

                half4 c = UniversalFragmentPBR(d, s);
                half l = min(dot(c.rgb, half3(0.2126, 0.7152, 0.0722)), 1.0);   // never brighter than white (the fog's budget, QF26)
                return half4(l, l, l, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
