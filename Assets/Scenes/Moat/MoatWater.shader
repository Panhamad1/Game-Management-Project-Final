Shader "Arena/MoatWater"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 pos : SV_POSITION; float2 water : TEXCOORD0; };
            Varyings vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(positionOS);
                o.water = positionOS.xz * 3.6;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.water;
                float r = length(p);
                clip(18.0 - r);
                float t = _Time.y;
                float2 q = p + .19*sin(p.yx*2.2 + t*.75) + .1*cos(p*3.4 - t);
                float wave = sin(q.x*3.4 + q.y + t) + cos(4.8*q.y - q.x - t*.87);
                float light = sin(2.1*q.x + 1.7*q.y - t*.6) + wave*.55;
                float3 col = lerp(float3(.006,.16,.29), float3(.025,.65,.67),
                    saturate(.68 - abs(r-15.5)*.11 + .13*light));
                col *= lerp(.46,1.0,smoothstep(11.9,13.4,r));
                float foam = 1.0-smoothstep(.03,.16,abs(r-12.15-.06*wave));
                float glint = smoothstep(1.65,1.98,wave)*smoothstep(.1,1.4,light);
                return half4(lerp(col,float3(.75,1,.98),saturate(.72*foam+.82*glint)),1);
            }
            ENDHLSL
        }
    }
}
