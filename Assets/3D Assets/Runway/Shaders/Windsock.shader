// A windsock sleeve that behaves like cloth without bones: the mouth stays on its ring, the sleeve sags towards the
// tail when the wind is weak, and a ripple travels from mouth to tail. Airport Animator feeds it per windsock.
Shader "Cloud Watch/Windsock"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.15
        _Mouth ("Mouth (world)", Vector) = (0, 0, 0, 0)
        _Along ("Downwind (world)", Vector) = (-1, 0, 0, 0)
        _Length ("Sleeve Length (m)", Float) = 5.9
        _Phase ("Ripple Phase", Float) = 0
        _Droop ("Sag At The Tail (part of length)", Float) = 0.12
        _Wave ("Ripple Size (part of length)", Float) = 0.085
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST, _Mouth, _Along;
        half4 _BaseColor;
        float _Smoothness, _Length, _Phase, _Droop, _Wave;
        CBUFFER_END

        // moves a world position (and its normal) to where the cloth is now
        void Cloth(inout float3 ws, inout float3 n)
        {
            float3 along = normalize(_Along.xyz);
            float3 side = normalize(cross(float3(0, 1, 0), along));
            float u = saturate(dot(ws - _Mouth.xyz, along) / _Length);           // 0 at the mouth ring, 1 at the tail
            float a = _Phase - u * 5.6, b = _Phase * 0.73 - u * 4.4 + 1.7;
            float grow = u * (0.35 + 0.65 * u);                                  // nothing moves at the ring
            float dgrow = 0.35 + 1.3 * u;
            float up = _Length * (_Wave * grow * sin(a) - _Droop * u * u);
            float across = _Length * _Wave * 0.7 * grow * sin(b);
            // slopes along the sleeve, to keep the lighting following the folds
            float dup = _Wave * (dgrow * sin(a) - 5.6 * grow * cos(a)) - 2.0 * _Droop * u;
            float dacross = _Wave * 0.7 * (dgrow * sin(b) - 4.4 * grow * cos(b));
            n = normalize(n - along * (dup * n.y + dacross * dot(n, side)));
            // the sagging, folded cloth reaches a little less far
            ws += float3(0, up, 0) + side * across - along * (_Length * 0.5 * _Droop * _Droop * u * u * u);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float fog : TEXCOORD3; };
            V vert (A v)
            {
                V o;
                o.ws = TransformObjectToWorld(v.p.xyz);
                o.n = TransformObjectToWorldNormal(v.n);
                Cloth(o.ws, o.n);
                o.cs = TransformWorldToHClip(o.ws);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }
            half4 frag (V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                float3 n = normalize(i.n) * (front ? 1.0 : -1.0);                  // the inside shows at the open mouth
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws), i.ws, half4(1, 1, 1, 1));
                // thin cloth lets some light through
                half sun = saturate(dot(n, l.direction)) + 0.3 * saturate(-dot(n, l.direction));
                half3 lit = albedo * (l.color * sun * l.shadowAttenuation + SampleSH(n));
                return half4(MixFog(lit, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float3 _LightDirection;
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            float4 vert (A v) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(v.p.xyz), n = TransformObjectToWorldNormal(v.n);
                Cloth(ws, n);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection)));
            }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            float4 vert (A v) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(v.p.xyz), n = TransformObjectToWorldNormal(v.n);
                Cloth(ws, n);
                return TransformWorldToHClip(ws);
            }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Lit"
}
