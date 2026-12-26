// =============================================================
// Crystal (shader)
// PURPOSE: The look of every crystal: cyan at the base fading through pale
//          blue-white to violet at the tip (along the shard's own length),
//          a bright rim where the edge turns away from the camera, simple
//          sun lighting, a sharp reflection of the nebula and nearby flashes
//          (from the reflection probe) and a soft glow so bloom picks it up.
// USED BY: the Crystal Glass material (Crystal, Crystal Cluster, Crystal Rock,
//          and the crystals growing on medium and large meteors).
// URP only (Universal Render Pipeline).
// =============================================================
Shader "OutDrift/Crystal"
{
    Properties
    {
        _BaseColor ("Base (bottom)", Color) = (0.22, 0.74, 0.97, 1)
        _MidColor ("Middle", Color) = (0.75, 0.85, 1.0, 1)
        _TipColor ("Tip", Color) = (0.61, 0.42, 0.95, 1)
        _GradientMin ("Gradient start (object Y)", Float) = -0.6
        _GradientMax ("Gradient end (object Y)", Float) = 0.6
        _Glow ("Glow", Range(0, 4)) = 0.9
        _RimColor ("Rim", Color) = (0.85, 0.95, 1.0, 1)
        _RimPower ("Rim sharpness", Range(0.5, 8)) = 2.5
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _MidColor, _TipColor, _RimColor;
                float _GradientMin, _GradientMax, _Glow, _RimPower;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float height : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.height = saturate((v.positionOS.y - _GradientMin) / max(0.001, _GradientMax - _GradientMin));
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float t = i.height;
                half3 col = t < 0.55 ? lerp(_BaseColor.rgb, _MidColor.rgb, t / 0.55)
                                     : lerp(_MidColor.rgb, _TipColor.rgb, (t - 0.55) / 0.45);
                float3 n = normalize(i.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light sun = GetMainLight();
                half diffuse = saturate(dot(n, sun.direction)) * 0.6 + 0.4;
                half3 ambient = SampleSH(n) * 0.6;
                half rim = pow(1.0 - saturate(dot(n, viewDir)), _RimPower);
                half3 c = col * (diffuse * sun.color + ambient) + col * _Glow + _RimColor.rgb * rim * 0.8;
                // Glassy facets: mirror the surroundings, strongest at grazing angles.
                half3 env = GlossyEnvironmentReflection(reflect(-viewDir, n), i.positionWS, 0.06h, 1.0h);
                c += env * (0.25 + rim * 0.75);
                c = MixFog(c, i.fog);
                return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS : POSITION; };
            float4 vert (A v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
