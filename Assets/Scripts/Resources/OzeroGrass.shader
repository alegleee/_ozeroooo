Shader "Ozero/Grass"
{
    Properties
    {
        _BaseColor ("Base", Color) = (0.34, 0.58, 0.22, 1)
        _TipColor  ("Tip", Color)  = (0.55, 0.78, 0.32, 1)
        _WindStrength ("Wind", Float) = 0.12
        _WindSpeed ("Wind Speed", Float) = 1.4
        _TrampleRadius ("Trample R", Float) = 1.5
        _TrampleStrength ("Trample", Float) = 0.85
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off
        ZWrite On

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _TipColor;
                float  _WindStrength;
                float  _WindSpeed;
                float  _TrampleRadius;
                float  _TrampleStrength;
            CBUFFER_END

            float3 _PlayerPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                float  fogF       : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posOS = IN.positionOS.xyz;
                float h = saturate(IN.uv.y);

                float3 worldPos = TransformObjectToWorld(posOS);

                float phase = worldPos.x * 0.35 + worldPos.z * 0.27;
                float wind = sin(_Time.y * _WindSpeed + phase) * _WindStrength * h;
                float wind2 = cos(_Time.y * _WindSpeed * 0.7 + phase * 1.3) * _WindStrength * 0.5 * h;
                worldPos.x += wind;
                worldPos.z += wind2;

                float2 d = worldPos.xz - _PlayerPosition.xz;
                float dist = length(d);
                float tr = saturate(1.0 - dist / max(_TrampleRadius, 0.01));
                tr = tr * tr * _TrampleStrength * h;
                if (tr > 0.001)
                {
                    float2 dir = dist > 0.001 ? d / dist : float2(1, 0);
                    worldPos.xz += dir * tr * 0.55;
                    worldPos.y -= tr * 0.35 * length(posOS.y);
                }

                OUT.positionCS = TransformWorldToHClip(worldPos);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                OUT.fogF = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 col = lerp(_BaseColor.rgb, _TipColor.rgb, IN.uv.y);
                col *= IN.color.rgb;
                Light light = GetMainLight();
                half nd = saturate(dot(float3(0,1,0), light.direction)) * 0.35 + 0.65;
                col *= nd * light.color.rgb;
                col = MixFog(col, IN.fogF);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
