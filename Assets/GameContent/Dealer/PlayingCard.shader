Shader "23 al Filo/Playing Card"
{
    Properties
    {
        _Atlas ("13 ranks by 4 suits and backs", 2D) = "white" {}
        _Face ("Face", Float) = 52
        _Flicker ("Distortion", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Atlas);
            SAMPLER(sampler_Atlas);
            CBUFFER_START(UnityPerMaterial)
                float _Face;
                float _Flicker;
            CBUFFER_END
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.uv = uv;
                return output;
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float face = IS_FRONT_VFACE(side, _Face, 52.0);
                float2 cell = float2(fmod(face, 13), floor(face / 13));
                float2 uv = (cell + clamp(input.uv, 0.002, 0.998)) / float2(13, 5);
                half4 paper = SAMPLE_TEXTURE2D(_Atlas, sampler_Atlas, uv);
                clip(paper.a - 0.5);
                float stripe = step(0.7, frac(input.uv.y * 3 + _Time.y * 2));
                paper.rgb = lerp(paper.rgb, paper.gbr * half3(1, 0.25, 1), stripe * _Flicker);
                paper.rgb *= 0.72 + 0.28 * input.uv.y;
                return paper;
            }
            ENDHLSL
        }
    }
}
