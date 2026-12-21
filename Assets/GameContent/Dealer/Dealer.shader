Shader "23 al Filo/Dealer"
{
    Properties
    {
        [Toggle] _Mask ("Mask", Float) = 0
        _Glove ("Glove", Color) = (1,0.90,0.73,1)
        _Ember ("Phosphor", Color) = (0.4,1,0.77,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Glove;
                half4 _Ember;
                float _Mask;
                float4 _Expression;
                float4x4 _Head;
                float4x4 _Left;
                float4x4 _Right;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 local : TEXCOORD2;
            };

            Varyings Vert(float4 position : POSITION, float3 normal : NORMAL)
            {
                Varyings output;
                output.world = TransformObjectToWorld(position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(normal);
                // The original rig uses centimetres. Project the inlay in bone space so
                // it follows the moving cube without relying on the FBX's UV seams.
                output.local = (mul(_Head, float4(output.world, 1)).xyz * 100.0 - float3(0,1.687,0)) / 2.184;
                return output;
            }

            half3 Face(float2 p, half3 base, half3 brass)
            {
                float2 a = abs(p);
                float d = max(a.x, a.y);
                float facet = max(d, (a.x + a.y) * 0.62);
                half3 glow = _Ember.rgb;
                half3 col = base;
                if (facet < 0.9) col *= 0.48;
                if (abs(facet - 0.89) < 0.023 || abs(facet - 0.79) < 0.012) col = brass;
                if (abs(a.x - 0.82) + abs(a.y - 0.82) < 0.083) col = brass * 1.8;
                if (abs(a.x - 0.68) + abs(a.y - 0.54) < 0.055) col = brass;
                if (abs(a.x + 1.3 * a.y - 1.03) < 0.025 && a.x < 0.48 && p.y > 0) col = brass;
                if (a.x + abs(p.y - 0.63) * 0.76 < 0.1) col = brass * 1.8;

                // A shutter around a luminous, independently moving pupil.
                float y = p.y - 0.13 + _Expression.z * (0.13 - 0.34 * a.x);
                float lid = (1 - a.x * 1.51) * (1 + a.x * 0.52);
                float iris = abs(y) - 0.32 * lid * _Expression.x;
                if (abs(y) < 0.43 * lid + 0.035 && a.x < 0.73) col = half3(0.001,0.001,0.003);
                if (abs(abs(y) - 0.43 * lid) < 0.024 && a.x < 0.68) col = brass;
                col += glow * 0.11 * saturate(1 - 6 * abs(iris)) * saturate(lid * 2);
                if (iris < 0 && a.x < 0.66)
                {
                    float2 q = float2(p.x - _Expression.y, y);
                    col = glow * (0.75 + saturate(-iris * 6) * 0.9);
                    if (length(q) < 0.255) col = glow * 0.36;
                    if (abs(q.x) * 1.85 + abs(q.y) < 0.25) col = half3(0.001,0.003,0.004);
                    if (length(q - float2(-0.09,0.105)) < 0.058) col = 1.5;
                }

                float grin = p.y + 0.54 - a.x * a.x * 0.50;
                float height = (0.11 + _Expression.w * 0.12) * saturate(1 - 2.3 * a.x * a.x);
                if (abs(grin) < height + 0.04 && a.x < 0.66) col = 0.001;
                if (abs(grin) < height && abs(frac(p.x * 8) - 0.5) < 0.38)
                    col = brass * (grin >= 0 ? 1.55 : 0.8);
                return col;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normal);
                float light = saturate(dot(n, normalize(float3(0.38,0.8,0.54))));
                float rim = pow(1 - saturate(dot(n, GetWorldSpaceNormalizeViewDir(input.world))), 3);
                half3 brass = half3(0.92, 0.39, 0.073) * (0.19 + light);
                half3 col;
                if (_Mask > 0.5)
                {
                    float3 p = input.local;
                    float3 a = abs(p);
                    float edge = min(max(a.x,a.y), min(max(a.y,a.z), max(a.x,a.z)));
                    col = half3(0.052,0.018,0.077) * (0.19 + light);
                    if (edge > 0.944) col *= 0.35;
                    if (abs(edge - 0.94) < 0.015) col = brass * 0.8;
                    if (p.z > 0.97) col = Face(p.xy, col, brass);
                    else if (abs(a.y - 0.85) < 0.025) col = brass;
                    col += half3(0.19,0.042,0.008) * rim;
                }
                else
                {
                    float3 left = mul(_Left, float4(input.world,1)).xyz;
                    float3 right = mul(_Right, float4(input.world,1)).xyz;
                    float wrist = 100 * (dot(left,left) < dot(right,right) ? left.y : right.y);
                    col = _Glove.rgb * (0.075 + floor(light * 5) * 0.205);
                    if (wrist < 0.08) col = half3(0.028,0.009,0.045) * (0.35 + light);
                    if (abs(wrist - 0.07) < 0.045 || abs(wrist + 0.12) < 0.04) col = brass;
                    col += half3(0.35,0.15,0.05) * rim;
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
