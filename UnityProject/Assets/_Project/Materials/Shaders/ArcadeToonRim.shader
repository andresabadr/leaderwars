Shader "ClashOfPowers/ArcadeToonRim"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.2, 0.35, 0.75, 1)
        _ShadowColor ("Shadow Color", Color) = (0.08, 0.12, 0.28, 1)
        _RimColor ("Rim Light Color", Color) = (1.0, 0.85, 0.35, 1)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 2.6
        _RimIntensity ("Rim Intensity", Range(0.0, 3.0)) = 1.35
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _HitFlash ("Hit Flash Amount", Range(0.0, 1.0)) = 0.0
        _HitFlashColor ("Hit Flash Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                float  fogFactor   : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowColor;
                half4 _RimColor;
                half  _RimPower;
                half  _RimIntensity;
                half4 _EmissionColor;
                half  _HitFlash;
                half4 _HitFlashColor;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);

                // 3-step comic-book cel-shading ramp (crisp silhouette readability)
                float ndl = dot(N, L) * 0.5 + 0.5;
                half band = step(0.42, ndl) * 0.65 + step(0.76, ndl) * 0.35;
                half3 litCol = lerp(_ShadowColor.rgb, _BaseColor.rgb, band) * mainLight.color;

                // Subtle crisp specular highlight on comic curves
                float3 H = normalize(L + V);
                half spec = step(0.92, max(0.0, dot(N, H))) * 0.25;

                // High-contrast Fresnel rim light so fighters always pop off 2.5D stages
                half fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                half rimBand = smoothstep(0.32, 0.52, fresnel) * _RimIntensity;
                half3 finalRgb = litCol + spec + (_RimColor.rgb * rimBand) + _EmissionColor.rgb;

                // Combat hitflash override
                finalRgb = lerp(finalRgb, _HitFlashColor.rgb * 1.4, _HitFlash);
                finalRgb = MixFog(finalRgb, IN.fogFactor);
                return half4(finalRgb, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
