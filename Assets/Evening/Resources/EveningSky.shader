Shader "Chair/EveningSky" {
Properties { _Phase("Time", Range(0,2))=0 }
SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 pos:SV_POSITION; float3 ray:TEXCOORD0;};
 V vert(float4 p:POSITION){V o;o.pos=UnityObjectToClipPos(p);o.ray=p.xyz;return o;}
 float _Phase;
 float hash(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
 float noise(float2 p){
 float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);
 return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);}
 float4 frag(V i):SV_Target{
 float3 d=normalize(i.ray);
 float t=saturate(_Phase),n=saturate(_Phase-1);
 float h=saturate(d.y);
 float2 p=d.xz/(h+.19)*2.1+_Time.y*.012;
 float c=.53*noise(p)+.26*noise(p*2.15)+.14*noise(p*4.6)+.07*noise(p*10);
 float cloud=smoothstep(.43,.75,c);
 float3 day=lerp(float3(.81,.91,1),float3(.055,.29,.76),sqrt(h));
 day=lerp(day,float3(.96,.97,1),cloud*.82);
 float3 dusk=lerp(float3(1,.17,.036),float3(.075,.035,.16),smoothstep(.24,.81,h));
 dusk=lerp(dusk,lerp(float3(.97,.29,.075),float3(.18,.05,.13),smoothstep(.28,.56,h)),cloud);
 float sun=length(d-normalize(float3(.22,lerp(.65,.37,t)-n*.52,1)));
 float3 sky=lerp(day,dusk,t)+float3(1,.71,.32)*(1-n)*(exp(-sun*7)*1.6+3*(1-smoothstep(.042,.046,sun)));
 float2 q=d.xz/(1+h)*90;
 float star=hash(floor(q));
 float spark=smoothstep(.86,1,star)*(1-smoothstep(.015,.102,length(frac(q)-.5)))*(.8+.2*sin(_Time.y*2+star*743));
 float2 uv=(d.xy-float2(.185,.53))/.058;
 float r=length(d-float3(.185,.53,sqrt(1-.185*.185-.53*.53)))/.052;
 float3 night=lerp(float3(.045,.074,.165),float3(.003,.007,.029),smoothstep(.08,.72,h))+spark+cloud*.012;
 if(d.z>0)night+=float3(.72,.86,1)*(exp(-r*1.35)*.54+(1-smoothstep(.97,1.02,r))*(.62+.31*noise(uv*5)+.2*noise(uv*13)));
 return float4(lerp(sky,night,n),1);}
 ENDCG
 }
}
}

