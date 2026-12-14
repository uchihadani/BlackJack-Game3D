Shader "23 al Filo/Pixel Display"
{
    Properties
    {
        [PerRendererData] _MainTex ("Camera", 2D) = "white" {}
        _Vignette ("Edge shading", Range(0, 1)) = 0.45
        _Steps ("Colour levels", Range(16, 128)) = 40
        _MenuFade ("Menu shading", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float _Vignette;
                float _Steps;
                float _MenuFade;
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

            float4 Frag(Varyings input) : SV_Target
            {
                // Anchor the pattern to the source pixels, independent of display scale.
                float2 pixel = floor(input.uv * _MainTex_TexelSize.zw);
                float2 uv = (pixel + 0.5) * abs(_MainTex_TexelSize.xy);
                float3 rgb = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                float2 p = uv * 2.0 - 1.0;
                rgb *= 1.0 - _Vignette * smoothstep(0.24, 1.8, dot(p, p));
                rgb *= lerp(1.0, 0.024 + 0.9 * smoothstep(0.22, 0.77, uv.x), _MenuFade);

                // Quantize in perceptual space so the darkest wood and felt keep their detail.
                float3 tone = LinearToSRGB(rgb);
                float dither = frac(52.982 * frac(dot(pixel, float2(0.06711, 0.005837))));
                tone = floor(tone * _Steps + dither) / _Steps;
                return float4(SRGBToLinear(tone), 1.0);
            }
            ENDHLSL
        }
    }
}
