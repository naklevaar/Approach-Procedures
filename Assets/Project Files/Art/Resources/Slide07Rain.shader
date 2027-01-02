// Continuous rain drawn over the whole view. Every column scrolls for ever, so there are no gaps or bands.
// Kept in a Resources folder so that APK and WebGL builds include it.
Shader "ATPL/Slide07 Rain"
{
    Properties
    {
        _Amount ("Amount", Range(0, 1)) = 0
        _Color ("Colour", Color) = (0.78, 0.83, 0.9, 1)
        _Slant ("Wind slant", Float) = 0.16
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Amount, _Slant;
            CBUFFER_END

            struct A { float4 p : POSITION; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };

            V vert (A v)
            {
                V o;
                // a quad just past the near plane that always fills the view of the camera drawing it
                float d = _ProjectionParams.y * 1.5;
                float3 vs = float3(v.p.x * d / UNITY_MATRIX_P._m00, v.p.y * d / abs(UNITY_MATRIX_P._m11), -d);
                o.cs = mul(UNITY_MATRIX_P, float4(vs, 1.0));
                o.uv = v.p.xy * 0.5 + 0.5;
                return o;
            }

            float Hash (float2 p)
            {
                float3 q = frac(float3(p.xyx) * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            // one sheet of streaks: columns across the screen height, drop cells down it, cells passed per second
            float Sheet (float2 p, float columns, float rows, float speed, float seed)
            {
                float x = (p.x + p.y * _Slant) * columns;
                float column = floor(x);
                float r = Hash(float2(column, seed));
                float y = p.y * rows + _Time.y * speed * (0.85 + 0.3 * r) + r * 37.0;
                float cell = floor(y);
                float h = Hash(float2(column + seed, fmod(cell, 289.0)));
                float shown = saturate((_Amount - h) * 5.0);          // more drops as the rain builds
                float across = abs(frac(x) - (0.25 + 0.5 * Hash(float2(cell, column))));
                float thin = 1.0 - smoothstep(0.03, 0.14, across);
                float f = frac(y);
                float along = smoothstep(0.0, 0.25, f) * (1.0 - smoothstep(0.45, 0.85, f));
                return thin * along * shown;
            }

            half4 frag (V i) : SV_Target
            {
                float2 p = float2(i.uv.x * _ScreenParams.x / _ScreenParams.y, i.uv.y);
                float rain = Sheet(p, 34.0, 3.5, 6.0, 1.0) * 0.55
                           + Sheet(p, 62.0, 6.0, 8.5, 7.0) * 0.40
                           + Sheet(p, 105.0, 10.0, 11.0, 13.0) * 0.28;
                float veil = 0.07 * _Amount;                            // thin grey wash of a heavy shower
                float alpha = saturate((rain + veil) * saturate(_Amount * 2.0));
                return half4(_Color.rgb, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
