Shader "MadBajaj/GradientSky"
{
    Properties
    {
        _Top ("Top", Color) = (.2,.4,.9,1) _Mid ("Horizon", Color) = (1,.7,.4,1) _Bottom ("Bottom", Color) = (.5,.4,.5,1)
        _SunColor ("Sun", Color) = (1,.95,.7,1) _SunDir ("Sun direction", Vector) = (0,.2,1,0) _SunSize ("Sun size", Range(0,.2)) = .05
        _Stars ("Stars", Range(0,1)) = 0 _Power ("Horizon sharpness", Range(.2,4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Top,_Mid,_Bottom,_SunColor; float4 _SunDir; half _SunSize,_Stars,_Power;
            struct V{float4 p:SV_POSITION;float3 d:TEXCOORD0;};
            V vert(float4 v:POSITION){V o;o.p=TransformObjectToHClip(v.xyz);o.d=v.xyz;return o;}
            float h(float3 p){p=frac(p*.3183+.1);p*=17;return frac(p.x*p.y*p.z*(p.x+p.y+p.z));}
            half4 frag(V i):SV_Target
            {
                float3 d=normalize(i.d);
                half3 c=d.y>0?lerp(_Mid.rgb,_Top.rgb,pow(saturate(d.y*1.6),_Power)):lerp(_Mid.rgb,_Bottom.rgb,saturate(-d.y*4));
                float s=dot(d,normalize(_SunDir.xyz)); float e=1-_SunSize*_SunSize;
                c+=_SunColor.rgb*(pow(saturate(s),12)*.28);
                c=lerp(c,_SunColor.rgb*1.15,smoothstep(e-.0012,e+.0008,s));
                float n=h(floor(d*110)); c+=_Stars*step(.9965,n)*saturate(d.y*3);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
