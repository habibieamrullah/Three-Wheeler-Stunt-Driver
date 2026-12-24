Shader "MadBajaj/ToonLiquid"
{
    Properties { _Deep ("Deep", Color)=(0,.4,.7,1) _Light ("Light", Color)=(.1,.8,.9,1) _Foam ("Foam", Color)=(1,1,1,1) _Scale ("Scale", Float)=.06 _Speed ("Speed", Float)=.5 _Line ("Foam width", Range(0,.3))=.06 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Deep,_Light,_Foam; float _Scale,_Speed,_Line; CBUFFER_END
            struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float f:TEXCOORD1;};
            V vert(float4 v:POSITION){V o;o.w=TransformObjectToWorld(v.xyz);o.p=TransformWorldToHClip(o.w);o.f=ComputeFogFactor(o.p.z);return o;}
            float2 r(float2 p){return frac(sin(float2(dot(p,float2(127.1,311.7)),dot(p,float2(269.5,183.3))))*43758.5);}
            float2 voro(float2 u,float t){float2 n=floor(u),f=frac(u);float a=8,b=8;for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){float2 g=float2(x,y),o=.5+.4*sin(t+6.283*r(n+g));float d=length(g+o-f);if(d<a){b=a;a=d;}else b=min(b,d);}return float2(a,b);}
            half4 frag(V i):SV_Target
            {
                float t=_Time.y*_Speed; float2 v=voro(i.w.xz*_Scale+t*.1,t);
                half far=saturate(length(i.w-_WorldSpaceCameraPos)/170);
                half3 c=lerp(_Deep.rgb,_Light.rgb,smoothstep(.1,.9,v.x));
                c=lerp(c,_Foam.rgb,(1-smoothstep(_Line*.5,_Line,v.y-v.x))*(1-far));
                return half4(MixFog(c,i.f),1);
            }
            ENDHLSL
        }
    }
}
