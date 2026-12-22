// 튀김기 기름 수면. 노란빛 갈색 반투명 액체가 출렁이고, 끓는 바구니 주변에는 거품이 올라온다. URP 전용.
// 분할된 수평 평면(유니티 기본 Plane)에 쓴다.
Shader "CinemaRush/FryerOil"
{
    Properties
    {
        _Color ("Oil Color", Color) = (0.95, 0.66, 0.1, 0.18)
        _DeepColor ("Ripple Color", Color) = (0.6, 0.32, 0.04, 0.26)
        _FoamColor ("Bubble Color", Color) = (1, 0.88, 0.5, 0.7)
        _WaveHeight ("Wave Height (m)", Float) = 0.004
        _WaveSpeed ("Wave Speed", Float) = 1.6
        _Glow ("Self Glow", Range(0, 1)) = 0.3
        _IdleBoil ("Idle Bubbles", Range(0, 1)) = 0.08
        _BoilRadius ("Boil Radius (m)", Float) = 0.2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Oil"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _DeepColor;
                half4 _FoamColor;
                float _WaveHeight;
                float _WaveSpeed;
                half _Glow;
                half _IdleBoil;
                float _BoilRadius;
            CBUFFER_END

            // 바구니별 끓는 중심(xyz, 월드)과 세기(w). FryerOil 컴포넌트가 채운다.
            float4 _Boil0;
            float4 _Boil1;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fog : TEXCOORD1;
            };

            float Boil(float2 xz)
            {
                float a = _Boil0.w * saturate(1.0 - distance(xz, _Boil0.xz) / _BoilRadius);
                float b = _Boil1.w * saturate(1.0 - distance(xz, _Boil1.xz) / _BoilRadius);
                return saturate(max(a, b) * 1.6);
            }

            float Wave(float2 xz, float t)
            {
                return sin(xz.x * 31.0 + t * 1.3) * 0.5
                     + sin(xz.y * 23.0 - t * 1.7) * 0.35
                     + sin((xz.x + xz.y) * 47.0 + t * 2.9) * 0.15;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            // 격자 칸마다 하나씩 부풀었다 터지는 거품. 반환값은 테두리 밝기.
            float Bubbles(float2 xz, float cell, float t, float density)
            {
                float2 grid = xz / cell;
                float2 id = floor(grid);
                float seed = Hash(id);
                float life = frac(t * (0.8 + seed) + seed * 7.0);
                float2 center = 0.5 + (float2(Hash(id + 3.1), Hash(id + 9.7)) - 0.5) * 0.5;
                float d = distance(frac(grid), center);
                float radius = 0.12 + life * 0.28;
                float ring = smoothstep(radius, radius - 0.06, d) * smoothstep(radius - 0.18, radius - 0.08, d);
                return ring * step(seed, density) * (1.0 - life * life);
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float boil = Boil(positionWS.xz);
                positionWS.y += Wave(positionWS.xz, t * (1.0 + boil)) * _WaveHeight * (1.0 + boil * 1.5);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 xz = input.positionWS.xz;
                float t = _Time.y * _WaveSpeed;
                float boil = Boil(xz);

                // 물결의 기울기로 법선을 만들어 반짝임이 흘러가게 한다.
                const float e = 0.004;
                float h = Wave(xz, t);
                float3 normal = normalize(float3((h - Wave(xz + float2(e, 0), t)) * 0.35, 1.0,
                                                 (h - Wave(xz + float2(0, e), t)) * 0.35));

                float ripple = saturate(h * 0.5 + 0.5);
                half4 oil = lerp(_DeepColor, _Color, ripple);

                Light light = GetMainLight();
                // 조명이 세도 액체가 하얗게 뜨지 않게 상한을 둔다. 뜨면 잠긴 바구니와 재료가 가려진다.
                half3 lighting = min(SampleSH(normal) + light.color * saturate(dot(normal, light.direction)) * 0.3 + _Glow, 0.6);
                half3 color = oil.rgb * lighting;

                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float spec = pow(saturate(dot(normal, normalize(view + light.direction))), 80.0);
                color += spec * 0.15;

                float density = lerp(_IdleBoil, 0.6, boil);
                float foam = saturate(Bubbles(xz, 0.028, t, density) + Bubbles(xz + 0.013, 0.017, t * 1.4, density * boil));
                color = lerp(color, _FoamColor.rgb * saturate(lighting + 0.2), foam * _FoamColor.a);

                float alpha = saturate(oil.a + foam * 0.35);
                color = MixFog(color, input.fog);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
