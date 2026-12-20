Shader "NeonTeahouse/NarrativeBackground"
{
    Properties
    {
        [PerRendererData] _MainTex ("Scene artwork", 2D) = "white" {}
        _BaseMap ("Legacy artwork binding", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _ReducedMotion ("Reduced Motion", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "NarrativeBackground"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite On
            ZTest LEqual
            Blend One Zero
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _ReducedMotion;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color * _BaseColor;
                return output;
            }
            float4 Frag(Varyings input) : SV_Target
            {
                float4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                float maxC = max(color.r, max(color.g, color.b));
                float minC = min(color.r, min(color.g, color.b));
                float chroma = maxC - minC;
                float isCyanNeon = step(0.18, chroma) * step(0.35, color.b) * step(0.35, color.g) * (1.0 - step(0.55, color.r));
                float isCrimsonNeon = step(0.24, chroma) * step(0.65, color.r) * (1.0 - step(0.42, color.g)) * (1.0 - step(0.45, color.b));
                float neonMask = saturate(isCyanNeon + isCrimsonNeon);
                float pulse = 1.0 + (1.0 - step(0.5, _ReducedMotion)) * neonMask * (0.065 * sin(_Time.y * 1.9 + input.uv.x * 4.0));
                float2 edge = abs(input.uv - 0.5) * 2.0;
                float edgeDist = max(edge.x, edge.y);
                float vignette = 1.0 - smoothstep(0.94, 1.0, edgeDist) * 0.14;
                return float4(saturate(color.rgb * pulse * vignette), 1.0);
            }
            ENDHLSL
        }
    }
}
