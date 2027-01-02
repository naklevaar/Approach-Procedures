Shader "Custom/ProceduralWater"
{
    Properties
    {
        // -----------------------------
        // WATER
        // -----------------------------
        _WaterColor ("Water Color", Color) = (0.02, 0.35, 0.45, 1)
        _DeepColor ("Deep Water Color", Color) = (0.005, 0.08, 0.12, 1)
        _ShallowColor ("Shallow Water Color", Color) = (0.05, 0.55, 0.60, 1)

        _WaterTransparency ("Water Transparency", Range(0,1)) = 0.65

        // -----------------------------
        // WAVES
        // -----------------------------
        _WaveHeight ("Wave Height", Range(0,2)) = 0.35
        _WaveScale ("Wave Scale", Range(0.1,10)) = 2
        _WaveSpeed ("Wave Speed", Range(0,3)) = 0.6

        _WaveDirection1 ("Wave Direction 1", Vector) = (1,0,0,0)
        _WaveDirection2 ("Wave Direction 2", Vector) = (0.3,0.8,0,0)

        _WaveLength1 ("Wave Length 1", Range(0.1,10)) = 2
        _WaveLength2 ("Wave Length 2", Range(0.1,10)) = 4

        // -----------------------------
        // NORMAL GENERATION
        // -----------------------------
        _NormalStrength ("Generated Normal Strength", Range(0,3)) = 1
        _NormalScale ("Normal Scale", Range(0.1,10)) = 2

        // -----------------------------
        // FOAM
        // -----------------------------
        _FoamColor ("Foam Color", Color) = (1,1,1,1)
        _FoamAmount ("Foam Amount", Range(0,1)) = 0.5
        _FoamSpeed ("Foam Speed", Range(0,3)) = 0.5
        _FoamScale ("Foam Scale", Range(0.1,10)) = 3

        // -----------------------------
        // SHORE
        // -----------------------------
        _ShoreDepth ("Shore Depth", Range(0.01,10)) = 2
        _ShoreFoam ("Shore Foam Amount", Range(0,2)) = 1
        _ShoreFoamWidth ("Shore Foam Width", Range(0.01,5)) = 1

        // -----------------------------
        // FRESNEL
        // -----------------------------
        _FresnelPower ("Fresnel Power", Range(0.1,10)) = 4
        _ReflectionStrength ("Reflection Strength", Range(0,2)) = 0.8

        // -----------------------------
        // SURFACE
        // -----------------------------
        _Smoothness ("Smoothness", Range(0,1)) = 0.85
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            // =========================================================
            // PROPERTIES
            // =========================================================

            float4 _WaterColor;
            float4 _DeepColor;
            float4 _ShallowColor;

            float _WaterTransparency;

            float _WaveHeight;
            float _WaveScale;
            float _WaveSpeed;

            float4 _WaveDirection1;
            float4 _WaveDirection2;

            float _WaveLength1;
            float _WaveLength2;

            float _NormalStrength;
            float _NormalScale;

            float4 _FoamColor;
            float _FoamAmount;
            float _FoamSpeed;
            float _FoamScale;

            float _ShoreDepth;
            float _ShoreFoam;
            float _ShoreFoamWidth;

            float _FresnelPower;
            float _ReflectionStrength;

            float _Smoothness;

            sampler2D _CameraDepthTexture;

            // =========================================================
            // STRUCTURES
            // =========================================================

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
            };

            // =========================================================
            // HASH / NOISE
            // =========================================================

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);

                return frac(p.x * p.y);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);

                f = f * f * (3.0 - 2.0 * f);

                float a = hash21(i);
                float b = hash21(i + float2(1,0));
                float c = hash21(i + float2(0,1));
                float d = hash21(i + float2(1,1));

                return lerp(
                    lerp(a,b,f.x),
                    lerp(c,d,f.x),
                    f.y
                );
            }

            // =========================================================
            // FBM
            // =========================================================

            float fbm(float2 p)
            {
                float value = 0;

                value += noise(p) * 0.5;
                p *= 2.0;

                value += noise(p) * 0.25;
                p *= 2.0;

                value += noise(p) * 0.125;
                p *= 2.0;

                value += noise(p) * 0.0625;

                return value;
            }

            // =========================================================
            // WAVE FUNCTION
            // =========================================================

            float Wave(
                float2 position,
                float2 direction,
                float wavelength,
                float speed,
                float amplitude
            )
            {
                direction = normalize(direction);

                float frequency = 6.2831853 / wavelength;

                float phase =
                    dot(position, direction) * frequency
                    +
                    _Time.y * speed;

                return sin(phase) * amplitude;
            }

            // =========================================================
            // WAVE HEIGHT
            // =========================================================

            float GetWaveHeight(float2 position)
            {
                float wave1 =
                    Wave(
                        position * _WaveScale,
                        _WaveDirection1.xy,
                        _WaveLength1,
                        _WaveSpeed,
                        _WaveHeight
                    );

                float wave2 =
                    Wave(
                        position * _WaveScale,
                        _WaveDirection2.xy,
                        _WaveLength2,
                        _WaveSpeed * 0.65,
                        _WaveHeight * 0.45
                    );

                // Small surface variation
                float n =
                    fbm(
                        position * _NormalScale
                        +
                        _Time.y * _WaveSpeed * 0.15
                    );

                return wave1 + wave2 + n * _WaveHeight * 0.15;
            }

            // =========================================================
            // GENERATED NORMAL
            // =========================================================

            float3 GenerateNormal(float2 position)
            {
                float epsilon = 0.05;

                float h =
                    GetWaveHeight(position);

                float hx =
                    GetWaveHeight(
                        position + float2(epsilon,0)
                    );

                float hz =
                    GetWaveHeight(
                        position + float2(0,epsilon)
                    );

                float dx =
                    (hx - h) / epsilon;

                float dz =
                    (hz - h) / epsilon;

                float3 normal =
                    normalize(
                        float3(
                            -dx * _NormalStrength,
                            1,
                            -dz * _NormalStrength
                        )
                    );

                return normal;
            }

            // =========================================================
            // VERTEX
            // =========================================================

            v2f vert(appdata v)
            {
                v2f o;

                float3 worldPosition =
                    mul(
                        unity_ObjectToWorld,
                        v.vertex
                    ).xyz;

                // Displace water surface
                float wave =
                    GetWaveHeight(
                        worldPosition.xz
                    );

                worldPosition.y += wave;

                o.worldPos = worldPosition;

                o.pos =
                    mul(
                        UNITY_MATRIX_VP,
                        float4(worldPosition,1)
                    );

                // Generated normal
                float3 localNormal =
                    GenerateNormal(
                        worldPosition.xz
                    );

                float3 worldNormal =
                    normalize(
                        mul(
                            (float3x3)unity_ObjectToWorld,
                            localNormal
                        )
                    );

                o.worldNormal =
                    worldNormal;

                o.uv = v.uv;

                o.screenPos =
                    ComputeScreenPos(o.pos);

                return o;
            }

            // =========================================================
            // SHORE DEPTH
            // =========================================================

            float GetDepth(float4 screenPos)
            {
                float2 uv =
                    screenPos.xy /
                    screenPos.w;

                float rawDepth =
                    SAMPLE_DEPTH_TEXTURE(
                        _CameraDepthTexture,
                        uv
                    );

                float sceneDepth =
                    LinearEyeDepth(rawDepth);

                float waterDepth =
                    LinearEyeDepth(
                        screenPos.z /
                        screenPos.w
                    );

                return max(
                    sceneDepth - waterDepth,
                    0
                );
            }

            // =========================================================
            // SHORE FOAM
            // =========================================================

            float GetShoreFoam(
                float depth,
                float2 worldPos
            )
            {
                float shoreMask =
                    1.0 -
                    saturate(
                        depth /
                        _ShoreDepth
                    );

                float movingNoise =
                    fbm(
                        worldPos *
                        _FoamScale
                        +
                        float2(
                            _Time.y *
                            _FoamSpeed,
                            0
                        )
                    );

                float foamPattern =
                    smoothstep(
                        0.35,
                        0.7,
                        movingNoise
                    );

                float foam =
                    shoreMask *
                    foamPattern *
                    _ShoreFoam;

                return saturate(foam);
            }

            // =========================================================
            // SURFACE FOAM
            // =========================================================

            float GetSurfaceFoam(float2 worldPos)
            {
                float wave =
                    GetWaveHeight(worldPos);

                float noiseValue =
                    fbm(
                        worldPos *
                        _FoamScale
                        -
                        _Time.y *
                        _FoamSpeed
                    );

                float foam =
                    smoothstep(
                        0.55,
                        0.8,
                        noiseValue
                    );

                // Foam around wave peaks
                foam *=
                    smoothstep(
                        0.15,
                        0.5,
                        wave
                    );

                return foam * _FoamAmount;
            }

            // =========================================================
            // FRESNEL
            // =========================================================

            float GetFresnel(
                float3 normal,
                float3 viewDir
            )
            {
                float fresnel =
                    1.0 -
                    saturate(
                        dot(
                            normal,
                            viewDir
                        )
                    );

                return pow(
                    fresnel,
                    _FresnelPower
                );
            }

            // =========================================================
            // FRAGMENT
            // =========================================================

            fixed4 frag(v2f i)
                : SV_Target
            {
                // -----------------------------------------
                // VIEW DIRECTION
                // -----------------------------------------

                float3 viewDir =
                    normalize(
                        _WorldSpaceCameraPos -
                        i.worldPos
                    );

                // -----------------------------------------
                // NORMAL
                // -----------------------------------------

                float3 generatedNormal =
                    GenerateNormal(
                        i.worldPos.xz
                    );

                float3 worldNormal =
                    normalize(
                        i.worldNormal +
                        generatedNormal *
                        _NormalStrength
                    );

                // -----------------------------------------
                // DEPTH
                // -----------------------------------------

                float depth =
                    GetDepth(
                        i.screenPos
                    );

                float shallowMask =
                    1.0 -
                    saturate(
                        depth /
                        _ShoreDepth
                    );

                // -----------------------------------------
                // WATER COLOR
                // -----------------------------------------

                float3 waterColor =
                    lerp(
                        _ShallowColor.rgb,
                        _DeepColor.rgb,
                        saturate(
                            depth /
                            _ShoreDepth
                        )
                    );

                waterColor =
                    lerp(
                        waterColor,
                        _WaterColor.rgb,
                        0.5
                    );

                // -----------------------------------------
                // FRESNEL
                // -----------------------------------------

                float fresnel =
                    GetFresnel(
                        worldNormal,
                        viewDir
                    );

                waterColor +=
                    fresnel *
                    _ReflectionStrength;

                // -----------------------------------------
                // SURFACE FOAM
                // -----------------------------------------

                float surfaceFoam =
                    GetSurfaceFoam(
                        i.worldPos.xz
                    );

                // -----------------------------------------
                // SHORE FOAM
                // -----------------------------------------

                float shoreFoam =
                    GetShoreFoam(
                        depth,
                        i.worldPos.xz
                    );

                // -----------------------------------------
                // COMBINE FOAM
                // -----------------------------------------

                float foam =
                    saturate(
                        surfaceFoam +
                        shoreFoam
                    );

                waterColor =
                    lerp(
                        waterColor,
                        _FoamColor.rgb,
                        foam
                    );

                // -----------------------------------------
                // TRANSPARENCY
                // -----------------------------------------

                // Direct control from the Inspector slider
                float alpha =
                    _WaterTransparency;

                // Keep foam opaque
                alpha =
                    max(
                        alpha,
                        foam
                    );

                // -----------------------------------------
                // OUTPUT
                // -----------------------------------------

                return fixed4(
                    waterColor,
                    saturate(alpha)
                );
            }

            ENDCG
        }
    }
}