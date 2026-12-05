Shader "TurkiyeAfet/VolumetricSmoke"
{
    Properties
    {
        _Density ("Duman Yoğunluğu", Range(0.1, 3.0)) = 1.15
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

                float n000 = Hash31(cell);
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
                return lerp(lerp(nx00, nx10, f.y), lerp(nx01, nx11, f.y), f.z);
            }

            float Fbm3D(float3 p)
            {
                float value = 0.0;
                float amplitude = 0.5;
                [unroll]
                for (int octave = 0; octave < 4; octave++)
                {
                    value += Noise3D(p) * amplitude;
                    p = p * 2.03 + float3(13.7, 7.1, 19.3);
                    amplitude *= 0.5;
                }
                return value;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Particle UVs define a soft, irregular cloud silhouette instead
                // of revealing the square billboard boundary.
                float2 p = (input.uv - 0.5) * 2.0;
                float time = _Time.y * _ScrollSpeed;

                float edgeNoise = Fbm3D(float3(p * 2.15, time * 0.55));
                float edgeNoiseDetail = Fbm3D(float3(p * 4.6 + 8.2, time * 0.8 + 3.7));
                float boundary = 0.66 + (edgeNoise - 0.5) * 0.30
                                      + (edgeNoiseDetail - 0.5) * 0.12;
                float radius = length(float2(p.x * 0.96, p.y * 1.04));
                float silhouette = 1.0 - smoothstep(boundary * 0.72, boundary * 1.10, radius);

                // Ray-march through a shallow 3D noise volume. This creates
                // internal billows and changing density rather than a flat texture.
                float accumulatedDensity = 0.0;
                const int SAMPLE_COUNT = 24;

                [unroll]
                for (int i = 0; i < SAMPLE_COUNT; i++)
                {
                    float depth = ((float)i + 0.5) / (float)SAMPLE_COUNT;
                    float3 samplePosition = float3(p * 2.25, (depth - 0.5) * 2.4);
                    samplePosition *= _NoiseScale * 0.42;
                    samplePosition += float3(2.1, -time * 1.25, 5.4);

                    float broad = Fbm3D(samplePosition);
                    float detail = Noise3D(samplePosition * 2.7 + float3(4.8, 1.3, 9.2));
                    float density = smoothstep(0.30, 0.78, broad * 0.78 + detail * 0.22);
                    density *= silhouette * _Density * 0.105;

                    accumulatedDensity += density * (1.0 - accumulatedDensity);
                }

                float softEdge = smoothstep(0.0, 0.22, silhouette);
                float alpha = saturate(accumulatedDensity * 1.75) * softEdge;
                alpha *= input.color.a;

                return half4(input.color.rgb, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
