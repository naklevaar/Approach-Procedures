// Painted ground markings that stay solid from any height. The paint is drawn just in front of the pavement (no
// z-fighting), never gets thinner than a set number of pixels, and fades by coverage instead of breaking up.
// Meshes are prepared by "Tools > Cloud Watch > Airport > 5 Steady Markings":
//   colour = paint colour, uv1 = outward direction at the edge of the strip, uv2.x = strip width in metres.
Shader "Cloud Watch/Marking"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.1
        _MinPixels ("Least Width On Screen (pixels)", Float) = 1.35
        _Lift ("Drawn Forward (part of distance)", Float) = 0.0004
    }
    SubShader
    {
        // after the opaque ground and the sky, before glass
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _Smoothness, _MinPixels, _Lift;
            CBUFFER_END
            TEXTURE2D(_CW_PoolMap); SAMPLER(sampler_CW_PoolMap);
            float4 _CW_PoolRect;
            half4 _CW_PoolColour;

            struct A { float4 p : POSITION; half4 colour : COLOR; float3 outward : TEXCOORD1; float2 width : TEXCOORD2; };
            struct V { float4 cs : SV_POSITION; half4 colour : COLOR; float3 ws : TEXCOORD0; float fog : TEXCOORD1; };

            V vert (A v)
            {
                V o;
                float3 ws = TransformObjectToWorld(v.p.xyz);
                float3 outward = mul((float3x3)UNITY_MATRIX_M, v.outward);
                float reach = length(outward);               // longer than 1 at a corner
                half cover = 1;
                if (reach > 0.001)
                {
                    // how many pixels one metre across the strip covers here, foreshortening included
                    float4 a = TransformWorldToHClip(ws), b = TransformWorldToHClip(ws + outward / reach);
                    if (a.w > 0.1 && b.w > 0.1)
                    {
                        float perMetre = max(length((b.xy / b.w - a.xy / a.w) * 0.5 * _ScreenParams.xy), 1e-4);
                        float pixels = v.width.x * perMetre;
                        float grow = min(max(_MinPixels - pixels, 0.0) * 0.5 / perMetre, 4.0);
                        ws += outward * grow;
                        cover = saturate(pixels / _MinPixels);
                    }
                }
                o.ws = ws;
                // towards the camera: the same place on screen, only nearer in depth
                float3 toEye = _WorldSpaceCameraPos - ws;
                float far = length(toEye);
                o.cs = TransformWorldToHClip(ws + toEye / max(far, 1e-4) * min(max(0.012, far * _Lift), far * 0.5));
                o.colour = half4(v.colour.rgb * _BaseColor.rgb, lerp(0.45, 1.0, sqrt(cover)));
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 frag (V i) : SV_Target
            {
                InputData input = (InputData)0;
                input.positionWS = i.ws;
                input.normalWS = float3(0, 1, 0);
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                input.shadowCoord = TransformWorldToShadowCoord(i.ws);
                input.fogCoord = i.fog;
                input.bakedGI = SampleSH(input.normalWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                input.shadowMask = half4(1, 1, 1, 1);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = i.colour.rgb;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                surface.alpha = 1;
                float2 w = i.ws.xz;
                if (_CW_PoolColour.a > 0.5 && w.x > _CW_PoolRect.x && w.y > _CW_PoolRect.y && w.x < _CW_PoolRect.z && w.y < _CW_PoolRect.w)
                {
                    float2 uv = (w - _CW_PoolRect.xy) / (_CW_PoolRect.zw - _CW_PoolRect.xy);
                    half light = SAMPLE_TEXTURE2D_LOD(_CW_PoolMap, sampler_CW_PoolMap, uv, 0).r * 1.6;
                    surface.emission = (i.colour.rgb * 3.0 + 0.045) * _CW_PoolColour.rgb * light;
                }
                half4 c = UniversalFragmentPBR(input, surface);
                return half4(MixFog(c.rgb, input.fogCoord), i.colour.a);
            }
            ENDHLSL
        }
    }
}
