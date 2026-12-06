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
                float n1 = Noise21(input.uv * _NoiseScale);
                float n2 = Noise21(input.uv * (_NoiseScale * 2.3) + 17.4);
                float edge = 0.78 + (n1 - 0.5) * 0.30 + (n2 - 0.5) * 0.12;
                float mask = 1.0 - smoothstep(edge - _Softness, edge + _Softness, radius);
                float centerFade = 1.0 - smoothstep(0.15, 1.0, radius);
                float wisps = saturate(0.65 + (n1 - 0.5) * 0.9);
                float alpha = mask * lerp(0.72, 1.0, centerFade) * wisps;
                alpha *= _Tint.a * input.color.a * _Density;
                half3 color = _Tint.rgb * input.color.rgb;
                color *= lerp(0.82, 1.12, n2);
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
