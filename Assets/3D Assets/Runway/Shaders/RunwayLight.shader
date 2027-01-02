// Cloud Watch runway lights: sharp points that stay strong far out on the approach and never swell into balls.
// Same quad format as Aerodrome/Airfield Light Glow (4 vertices on the lamp, uv = corner -1..1).
Shader "Cloud Watch/Runway Light"
{
    Properties
    {
        [Header(Size)]
        _Size ("Glow Radius (m)", Float) = 1.2
        _MinPixels ("Min Glow Radius (px at 1080p)", Range(2, 40)) = 9
        _CoreFraction ("Core Size (part of glow)", Range(0.03, 0.5)) = 0.14
        _MinCorePixels ("Min Core Radius (px at 1080p)", Range(0.5, 6)) = 1.6
        [Header(Brightness)]
        _Intensity ("Intensity (night fade)", Float) = 1
        _CoreBrightness ("Core Brightness", Range(0, 8)) = 2.2
        _GlowBrightness ("Glow Brightness", Range(0, 2)) = 0.35
        _Falloff ("Glow Falloff (higher = tighter)", Range(1, 40)) = 9
        _DistanceDim ("Far Lights Dimmer (0..1)", Range(0, 1)) = 0.35
        _NearBoost ("Close Up Glow Boost (x)", Range(1, 6)) = 1
        _NearBoostStart ("Full Boost Within (m)", Float) = 150
        _NearBoostEnd ("No Boost Beyond (m)", Float) = 700
        _CrowdStart ("Thin Out Beyond (m)", Float) = 350
        _CrowdFloor ("Least Brightness Far Away (part)", Range(0.01, 1)) = 0.07
        _NearFade ("Near Fade Distance (m)", Float) = 4
        _NearLevel ("Brightness Close Up (part of full)", Range(0.02, 1)) = 0.12
        _FullDistance ("Full Brightness From (m)", Float) = 900
        _FarLevel ("Brightness Very Far (part of full)", Range(0, 1)) = 0.3
        _CoreColour ("Core Keeps Its Colour", Range(0, 1)) = 0.6
        _FarCorePixels ("Core Radius Far Out (px at 1080p)", Range(0.5, 8)) = 3.2
        [HideInInspector] _TypeBrightness ("Type Brightness", Float) = 1
        [HideInInspector] _TypeSize ("Type Size", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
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

            float _Size, _MinPixels, _CoreFraction, _MinCorePixels, _Intensity, _CoreBrightness, _GlowBrightness, _Falloff, _DistanceDim, _NearFade, _NearLevel, _FullDistance, _FarCorePixels, _FarLevel, _CoreColour, _NearBoost, _NearBoostStart, _NearBoostEnd, _CrowdStart, _CrowdFloor;
            float _TypeBrightness, _TypeSize;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float2 flash : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;          // rgb = lamp colour x brightness
                float2 shape : TEXCOORD1;      // x = core radius in uv units, y = glow brightness
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 worldCenter = TransformObjectToWorld(v.vertex.xyz);
                float4 viewPos = mul(UNITY_MATRIX_V, float4(worldCenter, 1));
                float dist = max(-viewPos.z, 0.01);
                // metres per "1080p pixel" at this distance (perspective: 2 tan(fov/2) d / 1080): the minimum sizes are a
                // fixed share of the screen height, so a phone, a tablet and a monitor show the same glow (QC rev 15)
                float mpp = 2.0 * dist / (abs(UNITY_MATRIX_P[1][1]) * 1080.0)   /* negative when drawing into a texture */;
                // close up: a bigger, stronger glow that bloom picks up; exactly 1 beyond _NearBoostEnd, so wide views do not change
                float boost = lerp(max(_NearBoost, 1.0), 1.0, smoothstep(_NearBoostStart, max(_NearBoostEnd, _NearBoostStart + 1.0), dist));
                float want = _Size * _TypeSize * sqrt(boost);
                // far off, thousands of additive sprites pile up into white bars: each one gets dimmer and smaller with distance
                float crowd = clamp(pow(max(_CrowdStart, 1.0) / dist, 0.95), _CrowdFloor, 1.0);
                float size = max(want, _MinPixels * mpp * lerp(0.4, 1.0, crowd));
                // Pull the quad toward the camera far enough that the ground in front of the lamp cannot cut its lower
                // half off (seen from low down, the ground just below a lamp on screen is much nearer than the lamp).
                // For eye height h above the lamp, the ground at the glow's lower edge is dist*h/(h+size) away.
                // It moves along the line to the camera and shrinks with it, so on screen it stays exactly on the lamp.
                float h = max(abs(_WorldSpaceCameraPos.y - worldCenter.y), 0.3);
                float lift = min(dist * size / (h + size) + size * 0.6, dist * 0.85);
                float k = (dist - lift) / dist;
                viewPos.xyz *= k;
                viewPos.xy += v.uv * size * k;
                o.pos = mul(UNITY_MATRIX_P, viewPos);
                o.uv = v.uv;
                // core: a part of the glow, but never under _MinCorePixels on screen
                o.shape.x = clamp(max(_CoreFraction, lerp(_MinCorePixels, _FarCorePixels, saturate(dist / 2500.0)) * mpp / size), 0.02, 0.8);
                // far away the glow is held at a minimum pixel size; dim it as it is stretched so far lights read as points
                float stretch = saturate(want / size);
                float far = lerp(1.0, sqrt(stretch), _DistanceDim);
                float nearFade = saturate(dist / max(_NearFade, 0.01));
                o.shape.y = _GlowBrightness * far * sqrt(boost);
                o.color = float4(v.color.rgb * _Intensity * _TypeBrightness * boost * crowd * nearFade * lerp(_NearLevel, 1.0, smoothstep(0.0, 1.0, saturate(dist / max(_FullDistance, 1.0)))) * lerp(1.0, _FarLevel, smoothstep(700.0, 3500.0, dist)), 1);
                if (v.flash.y > 0.0 && frac(_Time.y * v.flash.y - v.flash.x) > 0.14) o.color.rgb = 0;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float r2 = dot(i.uv, i.uv);
                if (r2 >= 1.0) discard;
                // glow: inverse-square-like spread, windowed so it reaches exactly zero at the quad edge (no rim)
                float w = 1.0 - r2; w *= w;
                float glow = w / (1.0 + r2 * _Falloff);
                // core: tight gaussian of the core radius
                float c2 = i.shape.x * i.shape.x;
                float core = exp(-r2 / c2 * 2.0);
                float3 rgb = i.color.rgb * (core * _CoreBrightness + glow * i.shape.y);
                // the core turns slightly white-hot in the middle, like a real lamp seen at night
                rgb += core * core * _CoreBrightness * 0.5 * (1.0 - _CoreColour) * i.color.a * max(max(i.color.r, i.color.g), i.color.b);
                return half4(rgb, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
