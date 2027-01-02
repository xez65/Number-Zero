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
                // Quantize 1:1 to the 32x10 logical pixel grid aligned with the teacup mouth opening
                float2 puv = (floor(uv * float2(32.0, 10.0)) + 0.5) / float2(32.0, 10.0);

                // Strictly clip to the dark elliptical mouth opening inside the opaque porcelain rim
                // (zero bleed onto the gold rim or front ceramic body)
                float2 d = (puv - float2(0.5, 0.5)) / float2(0.435, 0.395);
                float ellipseR2 = dot(d, d);
                float insideMouth = step(ellipseR2, 1.0);

                // Progressive rising water level looking obliquely down into an opaque ceramic cup:
                // starts tucked behind the front rim (low puv.y) and climbs up the dark back inner wall
                float hasFill = step(0.01, _FillLevel);
                float fillNorm = saturate(_FillLevel / 0.72);
                float riseY = lerp(0.155, 0.80, fillNorm);

                // Capillary curve gently lifting at left/right inner walls + subtle surface ripples
                float xEdge = (puv.x - 0.5) * 2.0;
                float capillary = 0.045 * xEdge * xEdge;
                float wave1 = sin(puv.x * 16.0 + _WavePhase * 4.2) * (_WaveAmp * 0.45);
                float wave2 = cos(puv.x * 27.0 - _WavePhase * 2.9) * (_WaveAmp * 0.22);
                float surfaceY = clamp(riseY + capillary + wave1 + wave2, 0.10, 0.88);

                float belowSurface = step(puv.y, surfaceY) * insideMouth * hasFill;

                // Tea liquor diffusion from hot clear water toward steeped tea color
                // Higher floor preserves rich dark tea pigment across the entire mouth opening
                float depthMix = saturate(_BrewProgress * (1.34 - puv.y * 0.26));
                float4 fluid = lerp(_WaterColor, _LiquorColor, depthMix);

                // Subtle recessed depth shading near the front inner ceramic rim
                float frontShadow = lerp(0.84, 1.04, saturate((puv.y - 0.12) / 0.68));
                fluid.rgb *= frontShadow;

                // Concentric elliptical impact ripple rings (liquor-tinted specular so dark tea stays rich)
                float pourImpact = saturate((_WaveAmp - 0.026) / 0.038);
                float2 rippleOrigin = float2(0.5, lerp(0.16, riseY, 0.62));
                float2 rippleDelta = (puv - rippleOrigin) * float2(1.0, 2.5);
                float rippleDist = length(rippleDelta);
                float rippleWave = sin(rippleDist * 26.0 - _WavePhase * 11.5);
                float rippleRing = step(0.58, rippleWave) * step(rippleDist, 0.44) * pourImpact * belowSurface;
                float3 rippleCol = saturate(fluid.rgb * 1.44 + float3(0.055, 0.042, 0.028));
                fluid.rgb = lerp(fluid.rgb, rippleCol, rippleRing * 0.42);

                // Swirling tea leaf specks visible during steep diffusion
                float swirlA = sin(puv.x * 19.0 + _WavePhase * 1.6 + puv.y * 10.0);
                float swirlB = cos(puv.y * 17.0 - _WavePhase * 1.2 - puv.x * 8.0);
                float leafSpeck = step(0.86, swirlA * swirlB) * step(0.05, _BrewProgress) * step(puv.y, surfaceY - 0.09);
                fluid.rgb = lerp(fluid.rgb, fluid.rgb * float3(0.32, 0.42, 0.24), leafSpeck * 0.68);

                // Crisp curved surface meniscus highlight (liquor-tinted specular so dark tea never washes out)
                float distToSurface = abs(puv.y - surfaceY);
                float meniscus = step(distToSurface, 0.095) * belowSurface;
                float3 meniscusBase = saturate(fluid.rgb * 1.50 + float3(0.060, 0.042, 0.025));
                float3 meniscusCol = lerp(meniscusBase, float3(1.0, 0.88, 0.48), _GoldenGlow * 0.62);
                fluid.rgb = lerp(fluid.rgb, meniscusCol, meniscus * 0.46);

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
