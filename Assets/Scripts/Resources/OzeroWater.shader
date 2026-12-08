Shader "Ozero/Water"
{
    Properties
    {
        _Color ("Color", Color) = (0.18, 0.56, 0.88, 0.85)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fogF : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vp = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = vp.positionCS;
                OUT.positionWS = vp.positionWS;
                OUT.fogF = ComputeFogFactor(vp.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float2 p = IN.positionWS.xz;
                // лёгкая рябь: наклон нормали по синусам
                float nx = sin(p.x * 0.35 + t * 0.9) * 0.05 + sin(p.y * 0.8 - t * 1.3) * 0.03;
                float nz = sin(p.y * 0.4 + t * 1.1) * 0.05 + sin(p.x * 0.9 + t * 1.5) * 0.03;
                float3 n = normalize(float3(nx, 1.0, nz));
                float3 v = normalize(GetCameraPositionWS() - IN.positionWS);
                float fres = pow(1.0 - saturate(dot(n, v)), 3.0);

                Light l = GetMainLight();
                float3 col = lerp(_Color.rgb, float3(0.62, 0.8, 1.0), fres * 0.55);
                float daylight = saturate(l.direction.y * 1.5 + 0.35);
                col *= (0.25 + 0.75 * daylight);
                float spec = pow(saturate(dot(reflect(-l.direction, n), v)), 80.0);
                col += l.color * spec * 0.9;
                col = MixFog(col, IN.fogF);
                return half4(col, saturate(_Color.a + fres * 0.1));
            }
            ENDHLSL
        }
    }
}
