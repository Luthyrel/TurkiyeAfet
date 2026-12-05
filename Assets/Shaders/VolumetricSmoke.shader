Shader "TurkiyeAfet/VolumetricSmoke"
{
    Properties
    {
        _Density ("Duman Yoğunluğu", Range(0.1, 3.0)) = 1.0
        _NoiseScale ("Gürültü Ölçeği", Range(1.0, 8.0)) = 3.2
        _ScrollSpeed ("Yükselme Hızı", Range(0.0, 1.0)) = 0.16
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "RenderPipeline"="UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "VolumetricSmoke"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Density;
                float _NoiseScale;
                float _ScrollSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise3D(float3 p)
            {
                float3 cell = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(cell + float3(0, 0, 0));
                float n100 = Hash31(cell + float3(1, 0, 0));
                float n010 = Hash31(cell + float3(0, 1, 0));
                float n110 = Hash31(cell + float3(1, 1, 0));
                float n001 = Hash31(cell + float3(0, 0, 1));
                float n101 = Hash31(cell + float3(1, 0, 1));
                float n011 = Hash31(cell + float3(0, 1, 1));
                float n111 = Hash31(cell + float3(1, 1, 1));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);
                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);
                return lerp(nxy0, nxy1, f.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 centered = (input.uv - 0.5) * 2.0;
                float radial = length(centered);
                float edgeFade = 1.0 - smoothstep(0.48, 1.0, radial);

                float accumulated = 0.0;
                const int SAMPLE_COUNT = 28;

                [unroll]
                for (int i = 0; i < SAMPLE_COUNT; i++)
                {
                    float depth = ((float)i + 0.5) / (float)SAMPLE_COUNT;
                    float3 samplePos = float3(
                        centered * 1.45,
                        (depth - 0.5) * 2.0
                    );

                    samplePos *= _NoiseScale;
                    samplePos.y -= _Time.y * _ScrollSpeed;

                    float n1 = Noise3D(samplePos);
                    float n2 = Noise3D(samplePos * 1.91 + float3(7.1, 2.8, 4.6));
                    float density = saturate((n1 * 0.68 + n2 * 0.32) - 0.30);
                    density *= edgeFade;
                    density *= _Density * 0.22;

                    accumulated += density * (1.0 - accumulated);
                }

                float alpha = saturate(accumulated * 1.65) * input.color.a;
                alpha *= edgeFade;

                return half4(input.color.rgb, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}