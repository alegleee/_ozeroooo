Shader "Ozero/Terrain"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
            CBUFFER_END

            // фонари (заполняет Decor.cs): земля сама не получает дополнительные источники URP
            float _OzLampN;
            float4 _OzLampPos[12];
            float4 _OzLampCol[12];

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float2 uv         : TEXCOORD1;
                float4 color      : COLOR;
                float  depthM     : TEXCOORD2;   // глубина под уровнем земли, м
                float  flatness   : TEXCOORD3;   // 1 = ровная площадка, 0 = крутой склон
                float  fogF       : TEXCOORD4;
                float3 posWS      : TEXCOORD5;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vp = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs vn = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = vp.positionCS;
                OUT.normalWS = vn.normalWS;
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                OUT.depthM = -vp.positionWS.y;
                OUT.flatness = smoothstep(0.55, 0.9, vn.normalWS.y);
                OUT.fogF = ComputeFogFactor(vp.positionCS.z);
                OUT.posWS = vp.positionWS;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 t1 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).rgb;
                float3 alb = SRGBToLinear(IN.color.rgb) * t1;

                // слои земли: линии и оттенки только на склонах, на плоском дне их нет
                // Мягкий переход от травы к грунту возле кромки ямы: без резкой полосы.
                if (IN.depthM > 0.02)
                {
                    float grassBlend = smoothstep(0.02, 0.62, IN.depthM);
                    float dp = IN.depthM + 0.37;
                    float ly = floor(dp);
                    float f = frac(dp);
                    float st = 1.0 - IN.flatness;
                    float fade = 1.0 - smoothstep(0.12, 0.45, fwidth(dp));
                    float3 t2 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv * 1.3 + float2(0.37, 0.71)).rgb;

                    float seam = 1.0 - 0.28 * st * fade * (1.0 - smoothstep(0.0, 0.07, min(f, 1.0 - f)));
                    float lv = floor(dp / 6.0);
                    float lb = 1.0 - 0.4 * st * fade * (1.0 - smoothstep(0.0, 0.15, fmod(dp, 6.0))) * step(0.5, lv);
                    float3 lt = lerp(float3(1, 1, 1), 0.9 + 0.1 * float3(sin(lv * 1.3), sin(lv * 1.9 + 1.0), sin(lv * 2.7 + 2.0)), st);
                    float3 tn = 1.0 + 0.05 * st * float3(sin(ly * 1.7), sin(ly * 2.3 + 1.0), sin(ly * 3.1 + 2.0));

                    float3 dirtAlb = alb * lerp(float3(1, 1, 1), t2 * 1.12, 0.42) * tn * seam * lb * lt * pow(0.985, dp);
                    alb = lerp(alb, dirtAlb, grassBlend);
                }

                Light mainLight = GetMainLight();
                float3 n = normalize(IN.normalWS);
                float ndl = saturate(dot(n, mainLight.direction));
                float3 gi = SampleSH(n);
                float3 lit = alb * (mainLight.color * ndl + gi);
                float3 extra = 0;
                [loop] for (int li = 0; li < 12; li++)
                {
                    if (li >= (int)_OzLampN) break;
                    float3 d = _OzLampPos[li].xyz - IN.posWS;
                    float dist = length(d);
                    float att = saturate(1.0 - dist / _OzLampPos[li].w);
                    att *= att;
                    float nd = saturate(dot(n, d / max(dist, 0.001)) * 0.8 + 0.2);
                    extra += _OzLampCol[li].rgb * att * nd;
                }
                lit += alb * extra;
                lit = MixFog(lit, IN.fogF);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }
    }
}
