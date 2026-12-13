Shader "Vulps/GardenCreator/AvatarCopy"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha Cutoff, -1 for none", Float) = -1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Cutoff;
        CBUFFER_END

        float4x4 _Placement;
        float4 _HipUp;
        float _Fade;
        float _FadeTop;
        float _FadeBottom;

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float height : TEXCOORD2;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings Vert(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            float4x4 objectToWorld = GetObjectToWorldMatrix();
            float3 sourceWS = TransformObjectToWorld(input.positionOS.xyz);
            float3 hipWS = float3(objectToWorld._m03, objectToWorld._m13, objectToWorld._m23);
            float3 upWS = mul((float3x3)objectToWorld, _HipUp.xyz);
            upWS *= rsqrt(max(dot(upWS, upWS), 1e-8));
            output.height = dot(sourceWS - hipWS, upWS);
            float3 placedWS = mul(_Placement, float4(sourceWS, 1.0)).xyz;
            output.positionCS = TransformWorldToHClip(placedWS);
            output.normalWS = mul((float3x3)_Placement, TransformObjectToWorldNormal(input.normalOS));
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            return output;
        }

        half4 Albedo(Varyings input, out half alpha)
        {
            half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
            clip(albedo.a - _Cutoff);
            alpha = _Fade > 0.5 ? smoothstep(_FadeBottom, _FadeTop, input.height) : 1.0;
            return albedo;
        }

        half4 FragDepth(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            half alpha;
            Albedo(input, alpha);
            clip(alpha - 0.5);
            return 0;
        }

        half4 FragForward(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            half alpha;
            half4 albedo = Albedo(input, alpha);
            float3 normalWS = normalize(input.normalWS);
            Light light = GetMainLight();
            half3 lit = albedo.rgb * (light.color * saturate(dot(normalWS, light.direction)) + SampleSH(normalWS));
            return half4(lit, alpha);
        }
        ENDHLSL

        Pass
        {
            Name "DepthPrime"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragForward
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}
