Shader "Parcelbot/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.1, 0.1, 0.2, 1)
        _Mid ("Middle", Color) = (0.4, 0.25, 0.43, 1)
        _Low ("Low", Color) = (0.88, 0.54, 0.41, 1)
        _Stars ("Stars", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Top, _Mid, _Low;
            float _Stars;
            CBUFFER_END

            struct Input { float4 position : POSITION; };
            struct Output { float4 position : SV_POSITION; };

            Output Vert(Input i)
            {
                Output o;
                o.position = TransformObjectToHClip(i.position.xyz);
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            float4 Frag(Output i) : SV_Target
            {
                float2 uv = i.position.xy / _ScaledScreenParams.xy;
                float h = saturate((uv.y - 0.26) / 0.74);
                float3 c = h < 0.5 ? lerp(_Low.rgb, _Mid.rgb, h * 2.0) : lerp(_Mid.rgb, _Top.rgb, h * 2.0 - 1.0);
                float2 cell = floor(i.position.xy);
                float s = step(0.9985, Hash(cell)) * smoothstep(0.45, 0.8, h) * _Stars;
                return float4(c + s * 0.7, 1.0);
            }
            ENDHLSL
        }
    }
}
