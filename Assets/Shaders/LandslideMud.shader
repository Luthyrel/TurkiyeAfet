Shader "TurkiyeAfet/LandslideMud"
{
    Properties
    {
        _BaseColor ("Toprak Rengi", Color) = (0.38, 0.27, 0.19, 1)
        _NoiseScale ("Doku Ölçeği", Range(1, 12)) = 5.5
        _Displacement ("Yüzey Düzensizliği", Range(0, 0.25)) = 0.10
        _Wetness ("Islaklık", Range(0, 1)) = 0.32
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _NoiseScale;
                float _Displacement;
                float _Wetness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
            };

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
                float a = Hash31(cell);
                float b = Hash31(cell + float3(1,0,0));
                float c = Hash31(cell + float3(0,1,0));
                float d = Hash31(cell + float3(1,1,0));
                float e = Hash31(cell + float3(0,0,1));
                float f1 = Hash31(cell + float3(1,0,1));
                float g = Hash31(cell + float3(0,1,1));
                float h = Hash31(cell + float3(1,1,1));
                return lerp(lerp(lerp(a,b,f.x),lerp(c,d,f.x),f.y),
                            lerp(lerp(e,f1,f.x),lerp(g,h,f.x),f.y),f.z);
            }

            float Fbm(float3 p)
            {
                float n = 0;
                n += Noise3D(p) * 0.57;
                n += Noise3D(p * 2.03 + 13.7) * 0.29;
                n += Noise3D(p * 4.11 - 7.2) * 0.14;
                return n;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 p = input.positionOS.xyz;
                float3 n = normalize(input.normalOS);
                float variation = Fbm(p * _NoiseScale) - 0.5;
                p += n * variation * _Displacement;
                VertexPositionInputs pos = GetVertexPositionInputs(p);
                output.positionHCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(n);
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = input.positionOS * _NoiseScale;
                float broad = Fbm(p);
                float fine = Noise3D(p * 3.7 + 19.1);
                float streak = Noise3D(float3(p.x * 0.55, p.y * 1.8, p.z * 0.55));
                float variation = (broad - 0.5) * 0.34 + (fine - 0.5) * 0.12;
                half3 albedo = _BaseColor.rgb * (1.0 + variation);
                albedo *= lerp(0.88, 1.08, streak);

                float3 normalWS = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                float ndotl = saturate(dot(normalWS, mainLight.direction));
                half3 lighting = SampleSH(normalWS) + mainLight.color * (0.28 + ndotl * 0.72);
                half3 color = albedo * lighting;

                float smoothness = lerp(0.08, 0.34, _Wetness) * (0.75 + fine * 0.25);
                float3 viewDir = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                float3 halfDir = SafeNormalize(mainLight.direction + viewDir);
                float spec = pow(saturate(dot(normalWS, halfDir)), lerp(12.0, 42.0, smoothness)) * smoothness;
                color += mainLight.color * spec * 0.22;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
