Shader "NeonTeahouse/UI/CinematicVideoCAS"
{
    Properties
    {
        [PerRendererData] _MainTex ("Video Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Sharpness ("CAS Sharpness", Range(0, 1)) = 0.45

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
            Name "CinematicVideoCAS"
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
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            float _Sharpness;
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

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.texcoord;
                float2 texel = _MainTex_TexelSize.xy;

                half4 center = tex2D(_MainTex, uv);
                half3 e = center.rgb;

                // 5-tap AMD FidelityFX Contrast Adaptive Sharpening (CAS)
                // Attenuates automatically at extreme contrast (subtitles, impact frames) to prevent ringing.
                half3 b = tex2D(_MainTex, uv + float2(0.0, texel.y)).rgb;
                half3 d = tex2D(_MainTex, uv + float2(-texel.x, 0.0)).rgb;
                half3 f = tex2D(_MainTex, uv + float2(texel.x, 0.0)).rgb;
                half3 h = tex2D(_MainTex, uv + float2(0.0, -texel.y)).rgb;

                half3 mnRGB = min(min(min(d, e), min(f, b)), h);
                half3 mxRGB = max(max(max(d, e), max(f, b)), h);

                half3 rcpMRGB = 1.0 / max(mxRGB, half3(1e-4, 1e-4, 1e-4));
                half3 ampRGB = sqrt(saturate(min(mnRGB, 1.0 - mxRGB) * rcpMRGB));

                half peak = -1.0 / lerp(8.0, 5.0, saturate(_Sharpness));
                half3 wRGB = ampRGB * peak;
                half3 rcpWeightRGB = 1.0 / (1.0 + 4.0 * wRGB);

                half3 sharp = saturate(((b + d + f + h) * wRGB + e) * rcpWeightRGB);

                fixed4 col = fixed4(sharp, center.a) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
