// A rotating beacon's beam: soft additive light, brightest at the lamp and gone by its length.
Shader "Cloud Watch/Beacon Beam"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Strength ("Strength", Range(0, 1)) = 0.22
        _Length ("Length (m)", Float) = 95
        [HideInInspector] _Night ("Night", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _Strength, _Length, _Night;
            CBUFFER_END
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 off : TEXCOORD0; };
            V vert (A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = TransformObjectToWorld(v.p.xyz);
                o.off = ws - float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                o.cs = TransformWorldToHClip(ws);
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                float fade = 1.0 - saturate(length(i.off) / max(_Length, 1.0));
                return half4(_Color.rgb * (fade * fade * _Strength * _Night), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
