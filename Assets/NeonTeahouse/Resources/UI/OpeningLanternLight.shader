Shader "NeonTeahouse/UI/OpeningLanternLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _LightPos ("Lantern UV", Vector) = (0.0625, 0.8667, 0, 0)
        _LightRadius ("Lantern Radius", Range(0.05, 2.0)) = 0.14
        _LightWarmth ("Lantern Warmth", Range(0, 1)) = 0.15
        _HearthPos ("Hearth UV", Vector) = (0.0938, 0.2139, 0, 0)
        _HearthGlow ("Hearth Glow", Range(0, 1)) = 0.08
        _TimeSec ("Time Seconds", Float) = 0
        _IntroAlpha ("Intro Reveal", Range(0, 1)) = 1.0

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
            Name "OpeningLanternLight"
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
            float4 _LightPos;
            float _LightRadius;
            float _LightWarmth;
            float4 _HearthPos;
            float _HearthGlow;
            float _TimeSec;
            float _IntroAlpha;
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
                float4 baseTex = tex2D(_MainTex, uv);

                // Aspect-corrected radial distances on 16:9 canvas anchored to painted props
                float2 aspect = float2(1.7777778, 1.0);
                float flicker = 1.0 + 0.045 * sin(_TimeSec * 7.2) + 0.025 * sin(_TimeSec * 13.7);
                float hearthFlicker = 1.0 + 0.08 * sin(_TimeSec * 9.5 + 1.4) + 0.04 * cos(_TimeSec * 17.1);

                float2 swayPos = _LightPos.xy + float2(sin(_TimeSec * 1.9) * 0.0025, 0.0) * _LightWarmth;
                float distLantern = length((uv - swayPos) * aspect);
                float rad = max(0.05, _LightRadius * flicker);
                float lanternMask = saturate(1.0 - distLantern / rad);
                lanternMask = lanternMask * lanternMask * (3.0 - 2.0 * lanternMask);

                // Elliptical mask matching the real hanging paper lantern globe (0.036 x 0.076 UV half-axes)
                float2 dLanternEll = (uv - swayPos) / float2(0.036, 0.076);
                float ellSq = dot(dLanternEll, dLanternEll);
                float lanternBody = saturate(1.0 - ellSq);

                // Tight firebox grate mask matching the real painted charcoal stove lattice
                float distHearth = length((uv - _HearthPos.xy) * aspect);
                float2 dGrate = abs(uv - _HearthPos.xy) / float2(0.028, 0.020);
                float grateMask = saturate(1.0 - max(dGrate.x, dGrate.y));
                float hearthRad = max(0.08, (0.15 + 0.24 * _HearthGlow) * hearthFlicker);
                float hearthMask = saturate(1.0 - distHearth / hearthRad);
                hearthMask = hearthMask * hearthMask * _HearthGlow;

                float hallWake = _LightWarmth * 0.50;
                float combined = saturate(hallWake + lanternMask * 0.58 + hearthMask * 0.55);

                // Cool rain-night blue tint in shadow, natural warm lantern kiss tightly around the lantern
                float3 coolNight = baseTex.rgb * float3(0.14, 0.18, 0.28);
                float3 litColor = baseTex.rgb * lerp(float3(0.84, 0.88, 0.96), float3(1.06, 0.95, 0.82), saturate(lanternMask * _LightWarmth));
                float3 outRgb = lerp(coolNight, litColor, combined);

                // Subtle oiled-paper inner warmth + soft halo ring (preserves pixel texture, no blowout)
                float paperGlow = pow(lanternBody, 0.75) * _LightWarmth * flicker * 0.28;
                float coreFilament = exp(-ellSq * 4.5) * _LightWarmth * flicker * 0.26;
                float radialWash = exp(-distLantern * 11.5) * _LightWarmth * 0.24;
                outRgb += float3(0.95, 0.68, 0.24) * paperGlow;
                outRgb += float3(1.0, 0.95, 0.74) * coreFilament;
                outRgb += float3(0.96, 0.62, 0.22) * radialWash;

                // Cozy charcoal-red firebox lattice glow + gentle spill onto kettle underside
                float grateRadiance = grateMask * _HearthGlow * hearthFlicker * 0.58;
                float emberBloom = exp(-distHearth * 9.5) * _HearthGlow * hearthFlicker * 0.32;
                outRgb += float3(1.0, 0.48, 0.14) * grateRadiance;
                outRgb += float3(1.0, 0.42, 0.14) * emberBloom;

                // Subtle slanted rain refraction sheen in lit outer cone
                float rainPhase = uv.x * 58.0 + uv.y * 22.0 + _TimeSec * 6.5;
                float streak = step(0.965, frac(rainPhase)) * step(0.42, uv.y) * (0.04 + 0.08 * lanternMask);
                outRgb += float3(0.46, 0.76, 0.84) * streak;

                outRgb *= lerp(0.18, 1.0, saturate(_IntroAlpha));

                float4 col = float4(saturate(outRgb), baseTex.a) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
