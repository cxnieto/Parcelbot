Shader "Parcelbot/Pixel"
{
    Properties
    {
        _Steps ("Colour steps", Float) = 44
        _DepthEdge ("Depth edge", Float) = 0.9
        _Shade ("Outline shade", Range(0, 1)) = 0.5
        _Light ("Edge light", Range(0, 1)) = 0.12
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off

        Pass
        {
            Name "Pixel"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            float _Steps, _DepthEdge, _Shade, _Light;

            float Depth(float2 uv) { return min(LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams), 200.0); }

            static const float Bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 t = _BlitTexture_TexelSize.xy;
                float3 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb;

                float d = Depth(uv);
                float2 o[4] = { float2(t.x, 0), float2(-t.x, 0), float2(0, t.y), float2(0, -t.y) };
                float3 n = SampleSceneNormals(uv);
                float behind = 0, crease = 0;
                for (int i = 0; i < 4; i++)
                {
                    float gap = d - Depth(uv + o[i]);
                    behind = max(behind, gap);
                    if (abs(gap) < 0.25) crease = max(crease, 1.0 - dot(n, SampleSceneNormals(uv + o[i])));
                }
                float edge = step(_DepthEdge, behind) * step(d, 45.0);
                color *= 1.0 - edge * _Shade;
                color += color * _Light * step(0.35, crease) * (1.0 - edge) * step(d, 45.0);

                uint2 p = uint2(uv / t) % 4;
                float b = (Bayer[p.y * 4 + p.x] + 0.5) / 16.0 - 0.5;
                float3 g = pow(max(color, 0.0), 1.0 / 2.2);
                g = floor(g * _Steps + 0.5 + b) / _Steps;
                return float4(pow(saturate(g), 2.2), 1.0);
            }
            ENDHLSL
        }
    }
}
