Shader "NeonTeahouse/UI/TeaCupFluid"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FillLevel ("Fill Level", Range(0, 1)) = 0.0
        _WaveAmp ("Wave Amplitude", Range(0, 0.12)) = 0.025
        _WavePhase ("Wave Phase", Float) = 0.0
        _BrewProgress ("Brew Progress", Range(0, 1)) = 0.0
        _WaterColor ("Water Color", Color) = (0.76, 0.90, 0.94, 0.62)
        _LiquorColor ("Liquor Color", Color) = (0.88, 0.62, 0.24, 0.92)
        _GoldenGlow ("Golden Glow", Range(0, 1)) = 0.0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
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
            Name "TeaCupFluid"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                float4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _Color;
            float _FillLevel;
            float _WaveAmp;
            float _WavePhase;
            float _BrewProgress;
            float4 _WaterColor;
            float4 _LiquorColor;
            float _GoldenGlow;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.texcoord;
                // Quantize gently to keep fluid crisp inside the 16-bit pixel teacup
                float2 puv = floor(uv * float2(36.0, 26.0)) / float2(36.0, 26.0);

                // Teacup bowl mask (wider near rim, tapered near base)
                float bowlHalfWidth = lerp(0.28, 0.48, saturate(puv.y));
                float insideBowl = step(abs(puv.x - 0.5), bowlHalfWidth) * step(0.04, puv.y) * step(puv.y, 0.96);

                // Meniscus sinusoidal wave on liquid surface
                float wave1 = sin(puv.x * 12.0 + _WavePhase * 3.8) * _WaveAmp;
                float wave2 = cos(puv.x * 21.0 - _WavePhase * 2.3) * (_WaveAmp * 0.45);
                float surfaceY = clamp(_FillLevel, 0.0, 0.94) + wave1 + wave2;

                float hasFill = step(0.01, _FillLevel);
                float belowSurface = step(puv.y, surfaceY) * hasFill * insideBowl;

                // Diffusion gradient: darker at bottom near leaves, clearer near meniscus
                float depthMix = saturate(_BrewProgress * (1.25 - puv.y * 0.55));
                float4 fluid = lerp(_WaterColor, _LiquorColor, depthMix);

                // Swirling tea leaf specks rising during brew
                float swirlA = sin(puv.x * 18.0 + _WavePhase * 1.6 + puv.y * 9.0);
                float swirlB = cos(puv.y * 16.0 - _WavePhase * 1.2 - puv.x * 7.0);
                float leafSpeck = step(0.86, swirlA * swirlB) * step(0.05, _BrewProgress) * step(puv.y, surfaceY - 0.06);
                fluid.rgb = lerp(fluid.rgb, fluid.rgb * float3(0.32, 0.42, 0.24), leafSpeck * 0.72);

                // Crisp bright surface meniscus highlight
                float distToSurface = abs(puv.y - surfaceY);
                float meniscus = step(distToSurface, 0.055) * hasFill * insideBowl;
                float3 meniscusCol = lerp(float3(0.95, 0.98, 0.98), float3(1.0, 0.88, 0.52), _GoldenGlow);
                fluid.rgb = lerp(fluid.rgb, meniscusCol, meniscus * 0.78);

                // Golden sweet-spot shimmer band
                float shimmer = (0.5 + 0.5 * sin(puv.x * 14.0 - _WavePhase * 5.0)) * _GoldenGlow * 0.28;
                fluid.rgb += float3(0.98, 0.78, 0.34) * shimmer * belowSurface;

                float4 col = float4(saturate(fluid.rgb), fluid.a * belowSurface) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
