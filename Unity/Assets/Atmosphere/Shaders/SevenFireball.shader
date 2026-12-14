// QF76 (3): one billow of the escape's fireball - an opaque ball whose surface boils (3D noise pushes it out and in), white-hot in
// the creases, grey flame on the swells, black soot on the crests. Unlit, black / white / grey only. _Heat 1 = burning, 0 = smoke;
// _Cut > 0 eats holes in it until it is gone (the cloud thinning out). Opaque with depth, so the height fog lies over it properly.
Shader "Seven/Fireball"
{
    Properties
    {
        _Seed ("Seed", Float) = 0
        _Heat ("Heat", Range(0,1.5)) = 1
        _Cut ("Cut", Range(0,1.2)) = 0
        _Swell ("Swell", Float) = 0.42
        _Speed ("Boil speed", Float) = 1
        _Hot ("White-hot level", Float) = 2.2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Seed, _Heat, _Cut, _Swell, _Speed, _Hot;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; };
        struct V { float4 pos : SV_POSITION; float3 q : TEXCOORD0; float h : TEXCOORD1; float3 nw : TEXCOORD2; float3 vw : TEXCOORD3; };
        float H(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
        float N(float3 x)
        {
            float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(H(i), H(i + float3(1,0,0)), f.x), lerp(H(i + float3(0,1,0)), H(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(H(i + float3(0,0,1)), H(i + float3(1,0,1)), f.x), lerp(H(i + float3(0,1,1)), H(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        // billows: |noise| folds give round swells with sharp creases between them
        float Bil(float3 p) { return 1.0 - abs(N(p) * 2.0 - 1.0); }
        float Swells(float3 d) { float t = _Time.y * _Speed; float a = 1.0 - Bil(d * 1.9 + _Seed + float3(0, 0, -t * 0.9)); float b = 1.0 - Bil(d * 4.1 + _Seed * 1.7 + float3(t * 0.6, 0, -t * 1.6)); return a * 0.66 + b * 0.34; }
        V Vert(A i)
        {
            V o; float3 d = normalize(i.pos.xyz); float h = Swells(d);
            float3 p = i.pos.xyz * (1.0 - _Swell * 0.5 + _Swell * h);
            float3 w = TransformObjectToWorld(p); o.pos = TransformWorldToHClip(w); o.q = d; o.h = h;
            o.nw = TransformObjectToWorldNormal(d); o.vw = GetWorldSpaceViewDir(w); return o;
        }
        void Thin(V i) { if (_Cut > 0.001) { float n = N(i.q * 3.3 + _Seed * 3.1) * 0.6 + N(i.q * 8.0 - _Seed) * 0.4; clip(n - _Cut); } }
        ENDHLSL
        Pass
        {
            Name "SevenFireball"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(V i) : SV_Target
            {
                Thin(i);
                float t = _Time.y * _Speed; float3 d = normalize(i.q);
                float3 warp = float3(N(d * 3.0 + _Seed + t * 0.7), N(d * 3.0 - _Seed - t * 0.5), N(d * 3.0 + _Seed * 2.0)) - 0.5;
                float3 q = d * 5.0 + warp * 2.2 + _Seed + float3(0, 0, -t * 1.9);
                float fine = N(q) * 0.55 + N(q * 2.3 + 7.0) * 0.28 + N(q * 5.1 - 3.0) * 0.17;
                // creases (low) are where the fire shows, the swells' crests carry the soot
                float burn = saturate(1.15 - i.h * 1.05 + (fine - 0.5) * 1.5);
                float rim = saturate(dot(normalize(i.nw), normalize(i.vw)));
                burn *= lerp(0.45, 1.0, rim);
                float heat = saturate(burn * _Heat);
                float soot = 0.035 + 0.10 * fine * rim;
                float v = soot + smoothstep(0.30, 0.62, heat) * 0.26 + smoothstep(0.52, 0.84, heat) * 0.36 + smoothstep(0.84, 1.0, heat) * _Hot;
                return half4(v, v, v, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(V i) : SV_Target { Thin(i); return i.pos.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(V i) : SV_Target { Thin(i); return half4(normalize(i.nw), 0); }
            ENDHLSL
        }
    }
}
