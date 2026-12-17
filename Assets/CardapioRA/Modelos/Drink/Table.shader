Shader "ROS/Table" {
SubShader { Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;};
V vert(appdata_base v){ V o; o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
float4 frag(V i):SV_Target{
float d=length(i.world.xz);
float3 col=lerp(float3(.008,.006,.005),float3(.251,.192,.158),exp(-2.7*d));
col*=1-.7*exp(-920*d*d);
return float4(col,1);
}
ENDCG
} }
}
