Shader "Custom/PlayerTurnHighlightShader"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture (optional)", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _Aspect ("Aspect Ratio (Width / Height)", Float) = 1.7778
        _Speed ("Rotation Speed", Range(0, 5)) = 1
        _PatternScale ("Pattern Scale", Range(2, 20)) = 10
        _PatternStrength ("Color Blend Strength", Range(0, 1)) = 0.65
        _ColorSpin ("Color Spin Speed", Range(-2, 2)) = 0.1
        _Brightness ("Brightness", Range(0, 2)) = 1
        _Emission ("Color Glow", Range(0, 2)) = 0.15

        // Unity UI stencil (needed for Mask / RectMask2D)
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "RainbowBackgroundPass"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float _Aspect;
                half _Speed;
                half _PatternScale;
                half _PatternStrength;
                half _ColorSpin;
                half _Brightness;
                half _Emission;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color * _Color;
                return output;
            }

            // 6 colors cu cua 6 mat cube, tron muot theo goc quay.
            half3 Palette(float t)
            {
                const half3 c0 = half3(1.00, 0.12, 0.08); // Red
                const half3 c1 = half3(1.00, 0.45, 0.08); // Orange
                const half3 c2 = half3(0.05, 0.90, 0.25); // Green
                const half3 c3 = half3(0.08, 0.35, 1.00); // Blue
                const half3 c4 = half3(0.65, 0.08, 1.00); // Purple
                const half3 c5 = half3(1.00, 0.08, 0.65); // Pink

                t = frac(t) * 6.0;
                float f = frac(t);
                f = f * f * (3.0 - 2.0 * f); // smoothstep

                int i = (int)floor(t);

                half3 a = c0;
                half3 b = c1;

                if (i == 1) { a = c1; b = c2; }
                else if (i == 2) { a = c2; b = c3; }
                else if (i == 3) { a = c3; b = c4; }
                else if (i == 4) { a = c4; b = c5; }
                else if (i == 5) { a = c5; b = c0; }

                return lerp(a, b, f);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 1. Toa do (-1..1) tu tam anh, bu ti le khung hinh de vong xoan khong bi meo.
                float2 uv = (input.uv - 0.5) * 2.0;
                uv.x *= _Aspect;

                // 2. Spiral xoay.
                float radius = length(uv);
                float angle = atan2(uv.y, uv.x);

                float wave = 0.5 + 0.5 * sin(
                    radius * _PatternScale
                    - angle * 3.0
                    - _Time.y * _Speed * 2.0
                );

                // 3. Mau nen: 6 mau tron theo goc, co the xoay cham.
                float colorT = angle / 6.2831853 + 0.5 + _Time.y * _ColorSpin;
                half3 baseColor = Palette(colorT);

                // Giu mau co dinh, chi animate do dam nhat.
                half shade = lerp(1.0 - _PatternStrength, 1.0, wave);
                half3 patternColor = baseColor * shade;

                // 4. Khong dung directional light (background 2D) - chi sang + glow.
                half3 finalColor = patternColor * _Brightness
                                 + patternColor * _Emission;

                // Nhan voi sprite (neu co) + tint / alpha cua UI Image.
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 result = half4(finalColor, 1.0) * tex * input.color;

                return result;
            }

            ENDHLSL
        }
    }
}