Shader "Tideglass/Coast" {
    Properties {
        [HideInInspector] _BaseMap("White", 2D) = "white" {}
        [HideInInspector] _BaseColor("Tint", Color) = (1,1,1,1)
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.0
        [HideInInspector] _Cull("Cull", Float) = 0
    }
    SubShader {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass {
            Name "CoastalSun"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attr {float3 p: POSITION;float3 normal: NORMAL;half4 color: COLOR;};
            struct Data {float4 clip: SV_POSITION;float3 w: TEXCOORD0;half3 n: TEXCOORD1;half4 color: COLOR;};
            Data Vert(Attr i) {
                Data o;
                o.w = TransformObjectToWorld(i.p);
                o.clip = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(i.normal);
                o.color = i.color;
                return o;
            }
            half4 Frag(Data i): SV_Target {
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.w));
                half3 n = normalize(i.n);
                half3 ambient = max(SampleSH(n),half3(.24,.26,.29));
                half3 lighting = ambient + sun.color * saturate(dot(n,sun.direction)) * (.19 + .56 * sun.shadowAttenuation);
                half3 c = i.color.rgb;
                if(i.color.a < .4) {
                    float2 p = i.w.xz;
                    float t = _Time.y;
                    float waves = sin(p.y*8.+p.x+sin(p.x*3.+t)+t*1.6)+sin(p.y*7.7-p.x*.7-t);
                    float shore = .5+.5*cos(p.x*.9+sin(p.y*1.64)+t*.16);
                    c = lerp(c,half3(.028,.73,.68),.16*shore+.28*saturate(1.-length(p)*.075));
                    c += .033*waves*half3(.12,.85,1.)+smoothstep(1.91,2.,waves)*half3(.28,.29,.26);
                    lighting = half3(1.,1.,1.)*(.76+.24*sun.shadowAttenuation);
                } else if (i.color.a < .8) {
                    float glint = pow(saturate(sin(_Time.y*3.+(i.w.z+i.w.x)*5.)),12.);
                    c += glint*half3(.27,.2,.11);
                    lighting = half3(1.,1.,1.);
                }
                return half4(c*lighting,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
