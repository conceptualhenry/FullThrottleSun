Shader "Hidden/FullThrottle/VolumetricLightScattering"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

        TEXTURE2D_X(_OcclusionTex);
        float4 _OcclusionTex_TexelSize;

        float4 _SunParams;   // xy unused (per-eye), z = sun radius, w = base intensity
        float4 _SunWorldPos; // xyz = sun world position
        float4 _RayParams;   // x = decay, y = exposure, z = samples, w = density
        float4 _VLSColor;
        float4 _DepthFade;   // x = near, y = far, z = screen falloff

        // Near geometry = black (occludes). Sky / far = bright emitter.
        // Soft ramp recovers v1-like strength while still letting props cut shafts.
        float LightSourceMask(float rawDepth)
        {
            #if UNITY_REVERSED_Z
            if (rawDepth <= 0.00001)
                return 1.0;
            #else
            if (rawDepth >= 0.99999)
                return 1.0;
            #endif

            float eye = LinearEyeDepth(rawDepth, _ZBufferParams);
            // _DepthFade.x = near (dark), .y = far (full emit)
            return smoothstep(_DepthFade.x, max(_DepthFade.x + 0.01, _DepthFade.y), eye);
        }

        float SunDisk(float2 uv, float2 sunUV, float sunRadius)
        {
            float2 d = uv - sunUV;
            d.x *= _ScreenParams.x / max(1.0, _ScreenParams.y);
            float dist = length(d);
            float w = saturate(1.0 - dist / max(1e-4, sunRadius));
            // Broader falloff so the disk feeds stronger shafts like v1.
            return w * w * (0.35 + 0.65 * w);
        }

        // Per-eye clip projection. Quest 2 / Quest 3 / PC do not share one viewport,
        // so a single UV from C# puts the disk off-screen on the other headset.
        void GetEyeSun(out float2 sunUV, out float look)
        {
            sunUV = float2(-2.0, -2.0);
            look = 0.0;
            float4 clipPos = mul(UNITY_MATRIX_VP, float4(_SunWorldPos.xyz, 1.0));
            if (clipPos.w <= 0.001)
                return;
            sunUV = clipPos.xy / clipPos.w * 0.5 + 0.5;
            float falloff = max(0.05, _DepthFade.z);
            float t = 1.0 - saturate(distance(sunUV, float2(0.5, 0.5)) / falloff);
            look = t * t;
        }

        float OcclusionAt(float2 uv, float2 sunUV)
        {
            float rawDepth = SampleSceneDepth(uv);
            float source = LightSourceMask(rawDepth);
            float disk = SunDisk(uv, sunUV, max(1e-4, _SunParams.z));
            // Mix: strong sun disk + softer far contribution toward the sun (v1 feel).
            return source * saturate(disk + 0.45 * source * disk);
        }
        ENDHLSL

        // Pass 0: occlusion mask (bright = unoccluded sun/sky disk).
        Pass
        {
            Name "VLS_Occlusion"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragOcclusion

            half4 FragOcclusion(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                GetEyeSun(out float2 sunUV, out float look);
                float o = look > 0.001 ? OcclusionAt(input.texcoord, sunUV) : 0.0;
                return half4(o, o, o, 1);
            }
            ENDHLSL
        }

        // Pass 1: radial blur the occlusion mask toward the sun, then add shafts.
        Pass
        {
            Name "VLS_Scatter"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragScatter

            half4 FragScatter(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;

                half3 scene = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;

                GetEyeSun(out float2 sunUV, out float look);
                float intensity = _SunParams.w * look;
                float decay = saturate(_RayParams.x);
                float exposure = _RayParams.y;
                int samples = (int)clamp(_RayParams.z, 4.0, 64.0);
                float density = _RayParams.w;

                float2 delta = (sunUV - uv) * density / samples;
                float2 coord = uv;
                float illumination = 1.0;
                float accum = 0.0;

                // Sample the precomputed occlusion mask along the screen-space ray.
                // Occluders are black in the mask → shafts break behind them.
                [loop]
                for (int i = 0; i < samples; i++)
                {
                    coord += delta;
                    if (coord.x < 0.0 || coord.x > 1.0 || coord.y < 0.0 || coord.y > 1.0)
                        break;

                    float occl = SAMPLE_TEXTURE2D_X_LOD(_OcclusionTex, sampler_LinearClamp, coord, 0).r;
                    accum += occl * illumination;
                    illumination *= decay;
                }

                float shafts = accum * exposure * intensity / samples;
                half3 rays = _VLSColor.rgb * shafts;
                return half4(scene + rays, 1);
            }
            ENDHLSL
        }
    }
}
