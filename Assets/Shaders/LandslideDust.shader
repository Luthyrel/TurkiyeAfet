Shader "TurkiyeAfet/LandslideDust"
{
    Properties
    {
        _Tint ("Toz Rengi", Color) = (0.62, 0.49, 0.37, 0.72)
        _Softness ("Kenar Yumuşaklığı", Range(0.05, 0.8)) = 0.28
        _NoiseScale ("Doku Ölçeği", Range(2, 18)) = 7
        _Density ("Yoğunluk", Range(0.2, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Softness;
                float _NoiseScale;
                float _Density;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise21(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash21(i), Hash21(i + float2(1,0)), f.x),
                            lerp(Hash21(i + float2(0,1)), Hash21(i + 1), f.x), f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = (input.uv - 0.5) * 2.0;
                float radius = length(p);

                // Several noise layers deform the silhouette instead of leaving a smooth circle.
                float broad = Noise21(input.uv * (_NoiseScale * 0.55) + 3.1);
                float medium = Noise21(input.uv * (_NoiseScale * 1.7) + 19.7);
                float fine = Noise21(input.uv * (_NoiseScale * 3.8) + 41.2);
                float edgeNoise = (broad - 0.5) * 0.78
                                + (medium - 0.5) * 0.42
                                + (fine - 0.5) * 0.16;
                float edge = 0.73 + edgeNoise;
                float softness = max(_Softness, 0.05);
                float mask = 1.0 - smoothstep(edge - softness, edge + softness, radius);

                // Break up the interior into soft, uneven dust wisps.
                float cloudTexture = Noise21(input.uv * (_NoiseScale * 2.6) + 8.6);
                float wisps = saturate(0.38 + broad * 0.42 + medium * 0.34 + fine * 0.18);
                float centerFade = 1.0 - smoothstep(0.18, 1.12, radius);
                float alpha = mask * wisps * lerp(0.58, 1.0, centerFade);
                alpha *= lerp(0.48, 1.0, cloudTexture);
                alpha *= _Tint.a * input.color.a * _Density;

                // Fully discard the outside of the irregular cloud so a billboard's
                // rectangular corners can never show as opaque brown squares.
                clip(alpha - 0.008);

                half3 color = _Tint.rgb * input.color.rgb;
                color *= lerp(0.72, 1.18, broad * 0.65 + cloudTexture * 0.35);
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
