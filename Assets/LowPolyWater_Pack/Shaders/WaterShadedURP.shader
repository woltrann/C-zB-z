Shader "LowPolyWater/WaterShadedURP"
{
    Properties
    {
        _BaseColor("Water Color", Color) = (0.07, 0.44, 0.60, 0.9)
        _HorizonColor("Horizon Color", Color) = (0.26, 0.65, 0.73, 1)
        _FoamColor("Foam Color", Color) = (0.88, 0.97, 0.96, 1)
        _ShoreTex("Foam Texture", 2D) = "white" {}
        _FoamWidth("Shore Foam Width", Float) = 1.3
        _FoamTiling("Foam Tiling", Float) = 0.08
        _ShallowAlpha("Shallow Water Opacity", Range(0,1)) = 0.45
        _Shininess("Specular Power", Float) = 80
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "WaterForward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_ShoreTex);
            SAMPLER(sampler_ShoreTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _HorizonColor;
                half4 _FoamColor;
                float4 _ShoreTex_ST;
                float _FoamWidth;
                float _FoamTiling;
                float _ShallowAlpha;
                float _Shininess;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light sun = GetMainLight();
                half fresnel = pow(1.0h - saturate(dot(normal, view)), 4.0h);
                half3 color = lerp(_BaseColor.rgb, _HorizonColor.rgb, fresnel);
                color *= SampleSH(normal) + sun.color * (0.45h + 0.55h * saturate(dot(normal, sun.direction)));
                half3 halfway = normalize(sun.direction + view);
                color += sun.color * pow(saturate(dot(normal, halfway)), _Shininess) * 0.4h;

                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float surfaceDepth = -TransformWorldToView(input.positionWS).z;
                float waterDepth = max(0.0, sceneDepth - surfaceDepth);
                half edge = 1.0h - saturate(waterDepth / max(_FoamWidth, 0.01));
                float2 foamUV = input.positionWS.xz * _FoamTiling;
                half noiseA = SAMPLE_TEXTURE2D(_ShoreTex, sampler_ShoreTex, foamUV + _Time.y * float2(0.017, 0.012)).r;
                half noiseB = SAMPLE_TEXTURE2D(_ShoreTex, sampler_ShoreTex, foamUV * 1.37 - _Time.y * float2(0.011, 0.015)).r;
                half foam = edge * smoothstep(0.16h, 0.55h, noiseA * noiseB);
                color = lerp(color, _FoamColor.rgb, foam);
                color = MixFog(color, input.fogFactor);
                half opacity = lerp(_ShallowAlpha, _BaseColor.a, saturate(waterDepth / 4.0));
                return half4(color, saturate(opacity + foam * 0.1h));
            }
            ENDHLSL
        }
    }
}
