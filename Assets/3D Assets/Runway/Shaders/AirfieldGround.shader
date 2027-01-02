// The airport's flat ground: URP lit, plus what makes it look used. World-space variation on grass and pavement,
// painted light pools under the
// car park lamps (no real-time lights). Grass, paint and pavement are told apart by the atlas colour.
Shader "Cloud Watch/Airfield Ground"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Float) = 1
        _Smoothness ("Smoothness", Range(0, 1)) = 0.1
        [Header(Grass)]
        _GrassTone ("Grass Tone", Color) = (0.78, 0.82, 0.74, 1)
        _GrassVariation ("Grass Variation", Range(0, 1)) = 0.8
        _EdgeColour ("Colour At The Edge", Color) = (0.12, 0.16, 0.05, 1)
        _EdgeRect ("Grass Area (xmin, zmin, xmax, zmax)", Vector) = (-1540, -1555, -390, 1400)
        _EdgeWidth ("Edge Blend (m)", Float) = 90
        [Header(Wear)]
        _Wear ("Pavement Wear", Range(0, 1)) = 0.8
        _Runways ("Runway Centres (x1, x2), Touchdown (z1, z2)", Vector) = (-1035, -1370, -720, 630)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST, _EdgeRect, _Runways;
        half4 _BaseColor, _GrassTone, _EdgeColour;
        float _BumpScale, _Smoothness, _GrassVariation, _EdgeWidth, _Wear;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            // set by Parking Lights
            TEXTURE2D(_CW_PoolMap); SAMPLER(sampler_CW_PoolMap);
            float4 _CW_PoolRect;          // xmin, zmin, xmax, zmax of the map
            half4 _CW_PoolColour;         // rgb x night, a = on

            struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float4 t : TEXCOORD3; float fog : TEXCOORD4; };

            V vert (A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.ws = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(v.n);
                o.t = float4(TransformObjectToWorldDir(v.t.xyz), v.t.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag (V i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                float2 w = i.ws.xz;
                half smooth = _Smoothness;
                half lum = dot(albedo, half3(0.2126, 0.7152, 0.0722));
                half grass = saturate((albedo.g - max(albedo.r * 1.03, albedo.b * 1.25)) * 25.0);
                half paint = saturate((lum - 0.22) * 8.0) * (1.0 - grass);
                half road = (1.0 - grass) * (1.0 - paint);
                float broad = Noise(w / 75.0), mid = Noise(w / 11.0 + 17.3), fine = Noise(w / 2.3 + 5.1);

                // grass: mown bands, broad and fine patches, drier spots
                half3 g = albedo * _GrassTone.rgb;
                half var = lerp(0.88, 1.09, broad) * lerp(0.95, 1.04, mid) * lerp(0.98, 1.02, fine);
                g *= lerp(1.0, var, _GrassVariation);
                g = lerp(g, g * half3(1.18, 1.04, 0.85), saturate((Noise(w / 55.0 + 41.7) - 0.55) * 2.0) * _GrassVariation);

                // pavement: uneven colour, repair patches
                half3 r = albedo * lerp(1.0, lerp(0.91, 1.09, broad * 0.7 + mid * 0.3) * lerp(0.98, 1.02, fine), _Wear);
                half3 col = albedo * paint * lerp(1.0, lerp(0.94, 1.02, mid), _Wear) + g * grass + r * road;

                InputData input = (InputData)0;
                input.positionWS = i.ws;
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                float3 n = normalize(i.n);
                float3 tangent = normalize(i.t.xyz);
                float3 bitangent = cross(n, tangent) * i.t.w;
                input.normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(nTS, float3x3(tangent, bitangent, n)));
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                input.shadowCoord = TransformWorldToShadowCoord(i.ws);
                input.fogCoord = i.fog;
                input.bakedGI = SampleSH(input.normalWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = col;
                surface.smoothness = smooth;
                surface.occlusion = 1;
                surface.alpha = 1;

                // street and car park lamps
                if (_CW_PoolColour.a > 0.5 && i.ws.x > _CW_PoolRect.x && i.ws.z > _CW_PoolRect.y && i.ws.x < _CW_PoolRect.z && i.ws.z < _CW_PoolRect.w)
                {
                    float2 uv = (w - _CW_PoolRect.xy) / (_CW_PoolRect.zw - _CW_PoolRect.xy);
                    half light = SAMPLE_TEXTURE2D_LOD(_CW_PoolMap, sampler_CW_PoolMap, uv, 0).r * 1.6;
                    surface.emission = (col * 3.0 + 0.045) * _CW_PoolColour.rgb * (light * lerp(1.0, 0.3, grass));        // grass reflects less lamp light
                }

                half4 c = UniversalFragmentPBR(input, surface);
                c.rgb = MixFog(c.rgb, input.fogCoord);
                return half4(c.rgb, 1);
            }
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
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert (A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.p.xyz); }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V vert (A v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.cs = TransformObjectToHClip(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); return o; }
            half4 frag (V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Lit"
}
