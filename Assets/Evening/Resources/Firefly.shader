Shader "Chair/Firefly" {
SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Blend SrcAlpha One
 ZWrite Off Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V{float4 pos:SV_POSITION; float2 uv:TEXCOORD0;float4 col:COLOR;};
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0,float4 col:COLOR){V o;o.pos=UnityObjectToClipPos(p);o.uv=uv;o.col=col;return o;}
 float4 frag(V i):SV_Target{
 float r=length(i.uv-.5)*2;
 float core=1-smoothstep(.09,.2,r);
 return float4(lerp(float3(.69,1,.065),float3(1,1,.56),core),i.col.a*(core+.54*exp(-5*r)));}
 ENDCG
 }
}
}
