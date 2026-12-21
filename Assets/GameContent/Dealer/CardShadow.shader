Shader "23 al Filo/Card Shadow"
{
    Properties
    {
        _FeltHeight ("Felt height", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _FeltHeight;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float shade : TEXCOORD1;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(position.xyz);
                float lift = max(0, world.y - _FeltHeight);
                world.xz += float2(-0.14, -0.23) * lift;
                world.y = _FeltHeight + 0.01;
                output.position = TransformWorldToHClip(world);
                output.uv = uv;
                output.shade = 0.82 * saturate(1 - lift * 0.65);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 edge = abs(2 * input.uv - 1);
                return half4(0.005, 0.002, 0.004, input.shade * (1 - smoothstep(0.84, 1, max(edge.x, edge.y))));
            }
            ENDHLSL
        }
    }
}
