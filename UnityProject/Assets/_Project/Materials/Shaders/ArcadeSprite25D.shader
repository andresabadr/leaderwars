Shader "ClashOfPowers/ArcadeSprite25D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1,1,1,1)
        _HitFlash ("Hit Flash", Range(0, 1)) = 0
        _HitFlashColor ("Hit Flash Color", Color) = (1, 1, 1, 1)
        _AuraGlow ("Aura HDR Glow", Range(0, 2)) = 0
        _AuraColor ("Aura Color", Color) = (1, 0.8, 0.2, 1)
        _HueShift ("Palette Hue Shift", Range(0, 1)) = 0
        _SatScale ("Palette Sat Scale", Range(0, 2)) = 1
        _ValScale ("Palette Val Scale", Range(0, 2)) = 1
        _PaletteTint ("Palette Tint", Color) = (1, 1, 1, 1)
        _PaletteStrength ("Palette Strength", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "ArcadeSpriteForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float4 color       : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half  _HitFlash;
                half4 _HitFlashColor;
                half  _AuraGlow;
                half4 _AuraColor;
                half  _HueShift;
                half  _SatScale;
                half  _ValScale;
                half4 _PaletteTint;
                half  _PaletteStrength;
            CBUFFER_END

            half3 RgbToHsv(half3 c)
            {
                half4 K = half4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                half4 p = lerp(half4(c.bg, K.wz), half4(c.gb, K.xy), step(c.b, c.g));
                half4 q = lerp(half4(p.xyw, c.r), half4(c.r, p.yzx), step(p.x, c.r));
                half d = q.x - min(q.w, q.y);
                half e = 1.0e-4;
                return half3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
            }

            half3 HsvToRgb(half3 c)
            {
                half4 K = half4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
                half3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half4 col = tex * IN.color;

                // Skin- & ink-outline-preserving Arcade Alternate Palette Shift (for P1/P2 Color Select & Mirror Anti-Clash!)
                if (_PaletteStrength > 0.001h)
                {
                    half3 hsv = RgbToHsv(col.rgb);
                    // Preserve dark comic ink outlines (v < 0.14) and warm natural skin tones (hue 0.02..0.11, medium sat)
                    half inkProtect = smoothstep(0.09h, 0.24h, hsv.z);
                    half skinH = (1.0h - smoothstep(0.01h, 0.125h, abs(hsv.x - 0.068h) * 2.0h));
                    half skinS = smoothstep(0.12h, 0.22h, hsv.y) * (1.0h - smoothstep(0.50h, 0.68h, hsv.y));
                    half skinV = smoothstep(0.42h, 0.56h, hsv.z);
                    half skinMask = skinH * skinS * skinV;

                    half3 shiftedHsv = half3(frac(hsv.x + _HueShift), saturate(hsv.y * _SatScale), saturate(hsv.z * _ValScale));
                    half3 recolored = HsvToRgb(shiftedHsv) * _PaletteTint.rgb;
                    half blendMask = saturate(_PaletteStrength * inkProtect * (1.0h - skinMask * 0.85h));
                    col.rgb = lerp(col.rgb, recolored, blendMask);
                }

                // Subtle HDR aura rim lift for URP Bloom during Hypers / Factor Viral
                col.rgb += _AuraColor.rgb * _AuraGlow * 0.35 * col.a;

                // Crisp arcade white/crimson hitflash on impact
                col.rgb = lerp(col.rgb, _HitFlashColor.rgb * 1.45, _HitFlash);
                return col;
            }
            ENDHLSL
        }
    }
}
