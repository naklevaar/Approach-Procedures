// Emissive lens of an airfield lamp: the real lamp mesh glows in its own colour, no separate sprite.
// Far away a lens is smaller than a pixel, so the mesh itself is grown along its normals just enough to stay visible.
Shader "Cloud Watch/Lamp"
{
    Properties
    {
        [HDR] _EmissionColor ("Emission (driven by Airport Night Lights)", Color) = (1, 1, 1, 1)
        _BaseColor ("Lens Colour (unlit)", Color) = (0.8, 0.8, 0.8, 1)
        _LampRadius ("Lamp Radius (m)", Float) = 0.12
        _Grow ("Grow Lens (m, for lenses behind glass)", Float) = 0
        _MinPixels ("Smallest Radius (px at 1080p)", Range(0, 4)) = 1.3
        _FarLevel ("Brightness Very Far (part of full)", Range(0, 1)) = 0.75
        [Enum(Whole Mesh Is Lens,0,Lens From Emission Map,1,No Lens (Housing Only),2)] _MaskMode ("Glowing Part", Float) = 0
        [NoScaleOffset] _EmissionMap ("Lens Mask (Emission Map)", 2D) = "white" {}
        [NoScaleOffset] _BaseMap ("Housing Texture", 2D) = "white" {}
        _FlashRate ("Flashes per Second (0 = steady)", Float) = 0
        _FlashFarZ ("Flash Starts At (world Z)", Float) = 0
        _FlashSpan ("Flash Runs Over (m along Z, 0 = together)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest+50" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _EmissionColor, _BaseColor;
        float _Grow, _LampRadius, _MinPixels, _FarLevel, _MaskMode, _FlashRate, _FlashFarZ, _FlashSpan;
        CBUFFER_END
        float _CW_LampMinEmission, _CW_LampMinRange;     // set by Airport Night Lights
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

        float4 LampClip(float3 ws, float3 n, out float dist)
        {
            dist = max(-TransformWorldToView(ws).z, 0.01);
            float mpp = 2.0 * dist / (abs(UNITY_MATRIX_P[1][1]) * 1080.0);      // P11 is negative in render textures
            ws += n * max(_Grow, _MinPixels * mpp * clamp(350.0 / dist, 0.35, 1.0) - _LampRadius);
            // a little towards the camera: the pavement below never cuts the lamp in a coarse depth buffer
            ws += (_WorldSpaceCameraPos - ws) * 0.004;
            return TransformWorldToHClip(ws);
        }
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; float2 d : TEXCOORD2; float2 uv : TEXCOORD3; };
            V vert (A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.ws = TransformObjectToWorld(v.p.xyz);
                o.n = TransformObjectToWorldNormal(v.n);
                float dist;
                o.cs = LampClip(o.ws, o.n, dist);
                o.d = float2(dist, ComputeFogFactor(o.cs.z));
                o.uv = v.uv;
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws);
                Light l = GetMainLight();
                half ndl = saturate(dot(n, l.direction));
                half3 lens = _BaseColor.rgb * (l.color * ndl * 0.35 + unity_AmbientEquator.rgb * 0.5);
                // which part glows: the whole mesh, the lens marked white in the emission map, or nothing (housing only)
                half mask = 1.0;
                if (_MaskMode > 1.5) mask = 0.0;
                else if (_MaskMode > 0.5) { half3 m = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb; mask = saturate(max(max(m.r, m.g), m.b) * 1.5); }
                half3 housing = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * (l.color * ndl * 0.8 + unity_AmbientSky.rgb * 0.6 + unity_AmbientEquator.rgb * 0.4);
                // hotter towards the viewer, like a lit lens
                half face = saturate(abs(dot(n, v)));
                // close up, a lamp that is on never shines less than the minimum (fades out with distance: far lamps stay points)
                half3 ec = _EmissionColor.rgb;
                // judged by perceived brightness, so deep blue and red lamps glow as clearly as white ones
                half lum = dot(ec, half3(0.2126, 0.7152, 0.0722));
                float range = max(_CW_LampMinRange, 1.0);
                half floorE = _CW_LampMinEmission * 0.9 * (1.0 - smoothstep(range * 0.5, range, i.d.x));
                if (max(max(ec.r, ec.g), ec.b) > 0.01) ec *= clamp(floorE / max(lum, 0.001), 1.0, 16.0);
                half3 em = ec * mask * (0.7 + 0.6 * face * face) * lerp(1.0, _FarLevel, smoothstep(600.0, 3500.0, i.d.x));
                if (_FlashRate > 0.0) { float ph = _FlashSpan != 0.0 ? 0.8 * saturate((i.ws.z - _FlashFarZ) / _FlashSpan) : 0.0; if (frac(_Time.y * _FlashRate - ph) > 0.14) em *= 0.05; }
                // far off the lenses add up through bloom: thin them out like the glow sprites
                em *= clamp(420.0 / i.d.x, 0.18, 1.0);
                half on = saturate(max(max(em.r, em.g), em.b));
                half3 c = lerp(housing, lens * (1.0 - on), mask) + em;
                // lamps shine through haze better than the ground does
                return half4(lerp(MixFog(c, i.d.y), c, 0.6), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            float4 vert (A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); float d; return LampClip(TransformObjectToWorld(v.p.xyz), TransformObjectToWorldNormal(v.n), d); }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V vert (A v) { V o; UNITY_SETUP_INSTANCE_ID(v); float d; o.n = TransformObjectToWorldNormal(v.n); o.cs = LampClip(TransformObjectToWorld(v.p.xyz), o.n, d); return o; }
            half4 frag (V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
