Shader "Tideglass/Coast" {
    Properties {
        [HideInInspector] _BaseMap("White", 2D) = "white" {}
        [HideInInspector] _BaseColor("Tint", Color) = (1,1,1,1)
        [HideInInspector] _Reef("Bay", Vector) = (4,0,0,0)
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
            float4 _Reef;
            struct Attr {float3 p: POSITION;float3 normal: NORMAL;half4 color: COLOR;};
            struct Data {float4 clip: SV_POSITION;float3 w: TEXCOORD0;half3 n: TEXCOORD1;half4 color: COLOR;};
            Data Vert(Attr i) {
                Data o;
                if (i.color.a < .1) {
                    float beat = _Time.y * 3.2 + i.p.z * 1.9 - abs(i.p.x) * 2.8;
                    i.p.x *= 1. + sin(beat) * abs(i.p.x) * .19;
                    i.p.z += cos(beat) * abs(i.p.x) * .068;
                    i.p.x += .093 * sin(beat) * saturate(-i.p.z * 1.8 - .65);
                }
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
                if(i.color.a < .1) {
                    return half4(c * (.94 + .06 * sin(i.w.x*7.7 + i.w.z*5.3 + _Time.y)), 1);
                }
                if(i.color.a < .4) {
                    float2 p = i.w.xz;
                    float t = _Time.y;
                    float waves = sin(p.y*8.+p.x+sin(p.x*3.+t)+t*1.6)+sin(p.y*7.7-p.x*.7-t);
                    // Signed distance to the island grid and four sandbars.
                    float k = _Reef.x;
                    float2 q = abs(p) - k;
                    float shore = length(max(q,0.)) + min(max(q.x,q.y),0.);
                    shore = min(shore, length(p-float2(-k-2.25,k*1.05))-1.29);
                    shore = min(shore, length(p-float2(k+2.55,-k*.68))-1.4);
                    shore = min(shore, length(p-float2(k+2.9,k+2.2))-.78);
                    shore = min(shore, length(p-float2(-k-2.1,-k-1.6))-.72);
                    float depth = smoothstep(.04,4.1,shore + .075*waves);
                    half3 shallows = lerp(half3(.019,.54,.51),half3(.026,.45,.58),_Reef.y);
                    half3 offshore = lerp(half3(.004,.139,.29),half3(.006,.068,.23),_Reef.y);
                    c = lerp(shallows,offshore,depth);
                    float braid = sin(p.x*3.1+t*.68+cos(p.y*1.3)) + cos(4.*p.y+t*.94+sin(p.x*2.7));
                    float foam = 1.-smoothstep(.025,.077,abs(shore-.12-.046*waves));
                    c += half3(.018,.064,.054)*(1.-depth)*(1.-smoothstep(.02,.24,abs(braid)));
                    c += .019*waves*half3(.08,.85,1.) + smoothstep(1.90,2.,waves)*half3(.23,.27,.25);
                    c += foam*(.45+.16*waves)*half3(.82,.71,.67);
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
