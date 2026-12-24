Shader "Mercurialz/ToonVertexColor"
{
    // One material for the whole game. Vertex RGB is albedo; vertex alpha 0 marks self-lit parts.
    Properties
    {
        _Fade ("Fade", Range(0,1)) = 1
        _Flash ("Flash", Range(0,1)) = 0
        _ShadowTint ("Shadow Tint", Color) = (0.62, 0.62, 0.82, 1)
        _Rim ("Rim", Range(0,1)) = 0.18
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _ShadowTint;
            half _Fade;
            half _Flash;
            half _Rim;
        CBUFFER_END

        void DitherFade(float4 positionCS)
        {
            if (_Fade < 0.99)
            {
                const float m[16] = { 0.0,8.0,2.0,10.0, 12.0,4.0,14.0,6.0, 3.0,11.0,1.0,9.0, 15.0,7.0,13.0,5.0 };
                uint2 p = uint2(positionCS.xy) % 4;
                clip(_Fade - (m[p.y * 4 + p.x] + 0.5) / 16.0);
            }
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct A { float4 v : POSITION; float3 n : NORMAL; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; };

            V vert (A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.w = TransformObjectToWorld(i.v.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(i.n);
                o.c = half4(SRGBToLinear(i.c.rgb), i.c.a);
                return o;
            }

            half4 frag (V i) : SV_Target
            {
                DitherFade(i.p);
                half3 n = normalize(i.n);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w));
                half ndl = dot(n, l.direction);
                half ramp = smoothstep(-0.1, 0.35, ndl) * lerp(0.0, 1.0, l.shadowAttenuation);
                half3 lit = lerp(_ShadowTint.rgb, l.color, ramp);
                half3 view = GetWorldSpaceNormalizeViewDir(i.w);
                half rim = pow(1.0 - saturate(dot(n, view)), 3.0) * _Rim * saturate(n.y + 0.4);
                half3 col = i.c.rgb * lerp(half3(1,1,1), lit, i.c.a) + rim * i.c.a;
                col = lerp(col, half3(1,1,1), _Flash);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 v : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert (A i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 w = TransformObjectToWorld(i.v.xyz);
                float4 p = TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(i.n), _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return p;
            }
            half4 frag (float4 p : SV_POSITION) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 v : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert (A i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.v.xyz); }
            half4 frag (float4 p : SV_POSITION) : SV_Target { DitherFade(p); return 0; }
            ENDHLSL
        }
    }
}
