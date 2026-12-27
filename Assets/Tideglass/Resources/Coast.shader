Shader "Tideglass/Coast" {
    Properties {
        [HideInInspector] _BaseMap("White", 2D) = "white" {}
        [HideInInspector] _BaseColor("Tint", Color) = (1,1,1,1)
        [HideInInspector] _Reef("Bay", Vector) = (4,0,0,0)
        [HideInInspector] _Current("Watercourse", Float) = -1
        [HideInInspector] _Course("Origin and inlet", Vector) = (0,0,0,0)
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
            float _Current;
            float4 _Course;
            struct Attr {float3 p: POSITION;float3 normal: NORMAL;half4 color: COLOR;};
            struct Data {float4 clip: SV_POSITION;float3 w: TEXCOORD0;half3 n: TEXCOORD1;half4 color: COLOR;};
            Data Vert(Attr i) {
                Data o;
                float clock = _Time.y * (1. - _Reef.w);
                if (i.color.a < .1) {
                    float beat = clock * 3.2 + i.p.z * 1.9 - abs(i.p.x) * 2.8;
                    i.p.x *= 1. + sin(beat) * abs(i.p.x) * .19;
                    i.p.z += cos(beat) * abs(i.p.x) * .068;
                    i.p.x += .093 * sin(beat) * saturate(-i.p.z * 1.8 - .65);
                }
                else if (i.color.a < .16) {
                    float tip = saturate((abs(i.p.x) - .055) * 1.86);
                    float delay = abs(i.p.x) * 1.45;
                    i.p.y += .205 * tip * sin(clock * 5.26 - delay);
                    i.p.z += .064 * tip * sin(clock * 5.26 - delay - .8);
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
                float t = _Time.y * (1. - _Reef.w);
                if(i.color.a < .1) {
                    return half4(c * (.94 + .06 * sin(i.w.x*7.7 + i.w.z*5.3 + t)), 1);
                }
                if(i.color.a < .16) return half4(c,1);
                if(i.color.a < .4) {
                    float2 p = i.w.xz;
                    float waves = sin(p.y*8.+p.x+sin(p.x*3.+t)+t*1.6)+sin(p.y*7.7-p.x*.7-t);
                    // The coastal shelves, mill and village all break the foam
                    // line. Slight changes in wave phase mark successive bays.
                    float k = _Reef.x;
                    float2 q = abs(p) - k;
                    float shore = length(max(q,0.)) + min(max(q.x,q.y),0.);
                    shore = min(shore, length(p-float2(-k-2.27,k*1.05))-1.29);
                    shore = min(shore, length(p-float2(k+2.55,-k*.68))-1.46);
                    shore = min(shore, length(p-float2(k+3.33,k+2.39))-.91);
                    shore = min(shore, length(p-float2(-k-2.01,-k-1.47))-1.03);
                    shore = min(shore, length(p-float2(-k-4.569,-k*.419))-1.66);
                    shore = min(shore, length(p-float2(k+4.622,k*.16))-1.68);
                    float band = shore+.045*waves;
                    float depth = smoothstep(.13,4.2,band);
                    float a = cos(p.y*1.72+p.x*.18+t*.42+_Reef.z);
                    float b = sin(p.x*1.59-p.y*.39-t*.32);
                    float rippleField = sin(p.x*3.1+t*.68+a) + cos(4.*p.y+t*.94+b);
                    float lace = smoothstep(.021,.116,abs(rippleField+.28*a));
                    float net = abs(sin(a*2.7+b*1.8+1.6*rippleField));
                    half3 shallows = half3(.062,.618,.592);
                    half3 lagoon = half3(.014,.34,.47);
                    half3 offshore = half3(.003,.128,.269);
                    if (_Reef.y > 2.5) {
                        shallows = half3(.111,.654,.50);
                        lagoon = half3(.018,.341,.359);
                        offshore = half3(.006,.142,.233);
                    } else if (_Reef.y > 1.5) {
                        shallows = half3(.084,.595,.573);
                        lagoon = half3(.021,.287,.479);
                        offshore = half3(.038,.087,.25);
                    } else if (_Reef.y > .5) {
                        shallows = half3(.05,.52,.656);
                        lagoon = half3(.016,.229,.492);
                        offshore = half3(.007,.077,.212);
                    }
                    c = lerp(shallows,lagoon,smoothstep(.04,1.91,band));
                    c = lerp(c,offshore,depth);
                    float foam = 1.-smoothstep(.021,.059,abs(band-.125));
                    float wash = 1.-smoothstep(.008,.051,abs(band-.323-.061*a));
                    float caustic = (1.-lace)*(.44+.56*net)+(1.-smoothstep(.02,.33,net))*.46;
                    c += half3(.033,.092,.084)*caustic*(1.-depth);
                    c += half3(.008,.027,.026)*cos(rippleField*.72+waves*.62);
                    c += smoothstep(1.919,2.,waves)*half3(.183,.25,.23);
                    c += (foam*(.54+.15*a)+wash*max(0.,b*.26))*half3(.89,.81,.68);
                    c *= .73+.27*smoothstep(-.012,.192,shore);
                    lighting = half3(1.,1.,1.)*(.76+.24*sun.shadowAttenuation);
                } else if (i.color.a < .8) {
                    if (_Current > -.5) {
                        float2 p = i.w.xz - _Course.xy;
                        float path = length(p - _Course.zw);
                        float sparkle = smoothstep(.83, .999, cos(path*7.7 - 4.8*t));
                        if (_Current > 2.5) {
                            // Alternating bands are a second, non-colour signal for mixed water.
                            float foam = smoothstep(.33, .71, sin((p.x+p.y)*23. - t*1.6));
                            c = lerp(half3(.58,.029,.103),half3(.986,.405,.424),foam);
                        } else if (_Current > 1.5) {
                            c = half3(1.,.317,.016) + .09*cos(23.*path-4.*t)*half3(.01,1.,.095);
                        } else if (_Current > .5) {
                            c = half3(.003,.505,.96);
                        }
                        // The hand-cut white dashes begin at the parent cell,
                        // so all branches travel away from their own inlet.
                        float lateral = sin((p.x-p.y)*21. + cos((p.x+p.y)*12.+t) + t*.78);
                        float fleck = smoothstep(.72,.99,lateral)*smoothstep(.93,.996,cos(path*16. - 6.*t));
                        c *= .79 + .18*smoothstep(-.84,.93,lateral);
                        c += sparkle * half3(.188,.238,.163) + fleck*half3(.71,.61,.387);
                    } else if (i.color.a > .70) {
                        // Thin falling sheets of water at the west terrace.
                        float bead = .5+.5*cos(i.w.y*22.+t*9.+i.w.x*7.);
                        c += half3(.125,.22,.21)*bead*bead;
                    } else {
                        float glint = pow(saturate(sin(t*3.+(i.w.z+i.w.x)*5.)),12.);
                        c += glint*half3(.22,.15,.083);
                    }
                    lighting = half3(1.,1.,1.);
                }
                else if (i.color.a < .96) {
                    // A cool glaze with a broken highlight on the curved rims.
                    float2 p = i.w.xz;
                    float ripple = sin(p.x*19.+sin(p.y*12.))*cos(p.y*26.+p.x);
                    if (i.color.a < .855) {
                        c *= .88 + .049*ripple;
                        lighting = half3(.86,.89,.92);
                    } else {
                        half3 view = GetWorldSpaceNormalizeViewDir(i.w);
                        half3 polish = normalize(view+sun.direction);
                        half facing = saturate(dot(n,view));
                        half spec = pow(saturate(dot(n,polish)),24.);
                        c *= .825+.039*ripple;
                        c *= half3(1.,.959,.913);
                        c += (.045+.05*(1.-facing))*half3(.264,.381,.46);
                        c += spec*sun.shadowAttenuation*half3(.41,.345,.216);
                        lighting = lerp(lighting,half3(.87,.86,.84),.21);
                    }
                }
                return half4(c*lighting,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
