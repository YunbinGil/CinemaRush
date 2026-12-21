// 뒤집힌 껍데기(inverted hull) 외곽선. 앞면을 컬링하고 법선 방향으로 부풀려 그려서
// 오브젝트 본체 뒤로 삐져나온 가장자리만 보이게 한다. URP 전용.
Shader "CinemaRush/HighlightOutline"
{
    Properties
    {
        [HDR] _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
        _OutlineWidth ("Outline Width (m)", Float) = 0.02
        // 0 = 법선 방향, 1 = 메시 중심에서 바깥 방향. 각진 모델은 1에 가까울수록 모서리가 끊기지 않는다.
        _Smooth ("Corner Smoothing", Range(0, 1)) = 1
        _BoundsCenterOS ("Bounds Center (set by code)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+1" }

        Pass
        {
            Name "Outline"
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
                float _Smooth;
                float4 _BoundsCenterOS;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 radialOS = normalize(input.positionOS.xyz - _BoundsCenterOS.xyz);
                float3 dirOS = normalize(lerp(input.normalOS, radialOS, _Smooth));
                float3 normalWS = TransformObjectToWorldNormal(dirOS);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz) + normalWS * _OutlineWidth;
                output.positionCS = TransformWorldToHClip(positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}
