// =============================================================
// Weathered (shader)
// PURPOSE: Breaks up flat hull, wreck and rock colours with layered procedural
//          noise so nothing looks like one plastic colour:
//          - large grime and scorch patches (darker, rougher, less metallic)
//          - fine metal or rock grain
//          - panel seams and rivets on metal (projected from three sides, so
//            nothing stretches or tiles)
//          - small bumps, dents and pits that catch the light (the normal is
//            bent from the noise itself, so no normal map texture is needed)
//          - smoothness that follows the dirt: clean plating stays shiny,
//            dust and scorch go matte.
//          The noise lives in the object's own space (scaled to metres), so it
//          stays fixed to a moving meteor or wreck instead of sliding over it.
// USED BY: every non-glowing metal, wreck and rock material that
//          OutDriftBuilder makes (presets in OutDriftVisuals.cs).
// URP only (Universal Render Pipeline). Shadows, depth, depth-normals (for
// ambient occlusion) and motion vectors come from URP's own Lit passes.
// =============================================================
Shader "OutDrift/Weathered"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (0.5, 0.5, 0.5, 1)
        [HideInInspector] _BaseMap ("Base Map (unused, for Lit passes)", 2D) = "white" {}
        _Metallic ("Metallic", Range(0, 1)) = 0.5
        _Smoothness ("Smoothness (clean)", Range(0, 1)) = 0.65
        _DirtySmoothness ("Smoothness (grime and scorch)", Range(0, 1)) = 0.15

        [Header(Patches)]
        _GrimeColor ("Grime colour", Color) = (0.16, 0.13, 0.12, 1)
        _Grime ("Grime amount", Range(0, 1)) = 0.5
        _ScorchColor ("Scorch colour", Color) = (0.05, 0.04, 0.04, 1)
        _Scorch ("Scorch amount", Range(0, 1)) = 0.2
        _DustColor ("Dust colour (light patches)", Color) = (0.62, 0.58, 0.6, 1)
        _Dust ("Dust amount", Range(0, 1)) = 0.0
        _PatchSize ("Patch size (m)", Float) = 3.0

        [Header(Grain)]
        _GrainSize ("Grain size (m)", Float) = 0.08
        _Grain ("Grain in colour", Range(0, 1)) = 0.12
        _Brushed ("Brushed streaks (metal)", Range(0, 1)) = 0.5

        [Header(Panels)]
        _Seams ("Panel seams", Range(0, 1)) = 1.0
        _PanelSize ("Panel size (m)", Float) = 1.4
        _Rivets ("Rivets", Range(0, 1)) = 0.6

        [Header(Surface relief)]
        _Bump ("Bump strength", Range(0, 3)) = 1.0
        _Pits ("Pits and dents", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "UniversalMaterialType" = "Lit" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _GrimeColor, _ScorchColor, _DustColor;
                half _Metallic, _Smoothness, _DirtySmoothness;
                half _Grime, _Scorch, _Dust;
                float _PatchSize, _GrainSize, _PanelSize;
                half _Grain, _Brushed, _Seams, _Rivets, _Bump, _Pits;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionM : TEXCOORD2;   // object space, scaled to metres
                float3 normalOS : TEXCOORD3;
                half fog : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            // ---------------------------------------------------- noise
            float Hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }
            float Noise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash(i), b = Hash(i + float3(1, 0, 0)), c = Hash(i + float3(0, 1, 0)), d = Hash(i + float3(1, 1, 0));
                float e = Hash(i + float3(0, 0, 1)), g = Hash(i + float3(1, 0, 1)), h = Hash(i + float3(0, 1, 1)), k = Hash(i + float3(1, 1, 1));
                return lerp(lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y), lerp(lerp(e, g, f.x), lerp(h, k, f.x), f.y), f.z);
            }
            float Fbm(float3 p)
            {
                float s = 0.0, amp = 0.5;
                [unroll] for (int o = 0; o < 4; o++) { s += amp * Noise(p); p = p * 2.03 + 17.1; amp *= 0.5; }
                return s / 0.9375;
            }

            // Panel seams and rivets on one projected plane (uv in metres).
            float2 Panels(float2 uv)
            {
                float2 cell = uv / _PanelSize;
                float row = floor(cell.y);
                cell.x += frac(row * 0.5) + Hash(float3(row, 3.1, 7.7)) * 0.35;   // staggered rows, like real plating
                float2 f = frac(cell);
                float2 d = min(f, 1.0 - f) * _PanelSize;                       // distance to the nearest seam, m
                float seam = 1.0 - smoothstep(0.006, 0.022, min(d.x, d.y));
                // Rivets: small dots in a line just inside each horizontal seam.
                float along = frac(uv.x / 0.14) - 0.5;
                float rv = (1.0 - smoothstep(0.012, 0.024, length(float2(along * 0.14, d.y - 0.05)))) * step(0.035, d.x);
                return float2(seam, rv);
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                float3 scale = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
                o.positionM = v.positionOS.xyz * scale;
                o.normalOS = v.normalOS;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 pm = i.positionM;
                float3 n = normalize(i.normalWS);
                // How many metres one pixel covers: fine detail smaller than a pixel fades out
                // instead of sparkling.
                float footprint = length(fwidth(pm));
                float fineFade = saturate(1.0 - footprint / (_GrainSize * 1.5));
                float seamFade = saturate(1.0 - footprint / 0.035);

                // Large patches: grime (dark), scorch (black, burnt) and dust (light).
                float patchA = Fbm(pm / _PatchSize);
                float patchB = Fbm(pm / (_PatchSize * 0.7) + 41.7);
                float patchC = Fbm(pm / (_PatchSize * 1.3) + 83.3);
                float grime = smoothstep(0.62 - _Grime * 0.35, 0.82 - _Grime * 0.25, patchA) * step(0.001, _Grime);
                float scorch = smoothstep(0.70 - _Scorch * 0.30, 0.86 - _Scorch * 0.22, patchB) * step(0.001, _Scorch);
                float dust = smoothstep(0.60 - _Dust * 0.30, 0.85 - _Dust * 0.25, patchC) * step(0.001, _Dust);

                // Fine grain, with brushed streaks on metal (stretched along the object's length).
                float grain = lerp(0.5, Noise(pm / _GrainSize), fineFade);
                float streak = Noise(float3(pm.x * 0.6, pm.y * 0.6, pm.z) / (_GrainSize * float3(6.0, 6.0, 0.35)) + 9.1);

                // Panel seams and rivets, projected from three sides and blended by the normal.
                float3 w = pow(abs(normalize(i.normalOS)), 4.0);
                w /= max(1e-4, w.x + w.y + w.z);
                float2 px = Panels(pm.zy), py = Panels(pm.xz), pz = Panels(pm.xy);
                float2 panel = (px * w.x + py * w.y + pz * w.z) * float2(_Seams, _Rivets * _Seams) * seamFade;
                panel.y *= saturate(1.0 - footprint / 0.02);

                // Pits and dents (ridged noise), for craters on rock and dents on battered metal.
                float pits = 1.0 - abs(Fbm(pm / (_PatchSize * 0.35) + 5.3) * 2.0 - 1.0);
                pits = smoothstep(0.55, 1.0, pits) * _Pits;

                // ---------------------------------------------------- colour
                half3 albedo = _BaseColor.rgb;
                albedo *= 1.0 + (grain - 0.5) * _Grain * 2.0;
                albedo = lerp(albedo, albedo * 0.8 + _GrimeColor.rgb * 0.5, grime * 0.85);
                albedo = lerp(albedo, _DustColor.rgb, dust * 0.55);
                albedo = lerp(albedo, _ScorchColor.rgb, scorch * 0.9);
                albedo *= 1.0 - panel.x * 0.45;
                albedo = lerp(albedo, albedo * 1.25, panel.y * 0.6);

                half dirt = saturate(max(max(grime, scorch), dust));
                half smooth = lerp(_Smoothness, _DirtySmoothness, dirt);
                smooth += (streak - 0.5) * 0.18 * _Brushed * (1.0 - dirt);
                smooth = lerp(smooth, _DirtySmoothness, panel.x * 0.6);
                smooth = saturate(smooth - pits * 0.15);
                half metal = _Metallic * (1.0 - scorch * 0.7) * (1.0 - dust * 0.5);

                // ---------------------------------------------------- bumps
                // Height field: seams dip in, rivets stand up, grain and pits roughen the surface.
                float height = -panel.x * 0.6 + panel.y * 0.5 + (grain - 0.5) * 0.25 - pits * 0.8 + (patchA - 0.5) * 0.15;
                float3 dpdx = ddx(i.positionWS), dpdy = ddy(i.positionWS);
                float dhdx = ddx(height), dhdy = ddy(height);
                float3 r1 = cross(dpdy, n), r2 = cross(n, dpdx);
                float det = dot(dpdx, r1);
                float3 grad = sign(det) * (dhdx * r1 + dhdy * r2);
                float3 nb = normalize(abs(det) * n - grad * _Bump * 0.06);
                n = any(isnan(nb)) ? n : nb;

                // ---------------------------------------------------- lighting
                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = n;
                input.viewDirectionWS = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = i.fog;
                input.bakedGI = SampleSH(n);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.metallic = metal;
                s.smoothness = smooth;
                s.normalTS = half3(0, 0, 1);
                s.occlusion = 1.0 - panel.x * 0.5 - pits * 0.3;
                s.alpha = 1.0;

                half4 c = UniversalFragmentPBR(input, s);
                c.rgb = MixFog(c.rgb, i.fog);
                return half4(c.rgb, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/MotionVectors"
    }
    FallBack "Universal Render Pipeline/Lit"
}
