Shader "ROS/Slush"
{
    Properties
    {
        _MainTex ("Fruta e espuma", 2D) = "white" {}
        [Normal] _BumpMap ("Microbolhas", 2D) = "bump" {}
        _Color ("Tonalidade", Color) = (0.91,0.42,0.38,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _BumpMap;
            float4 _Color;
            struct Surface
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 tangent : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };
            Surface vert(appdata_full v)
            {
                Surface o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.tangent = float4(UnityObjectToWorldDir(v.tangent.xyz),v.tangent.w*unity_WorldTransformParams.w);
                o.uv = v.texcoord.xy;
                return o;
            }
            float4 frag(Surface i) : SV_Target
            {
                float3 base = tex2D(_MainTex,i.uv).rgb;
                float3 detail = UnpackNormal(tex2D(_BumpMap,i.uv));
                float3 n = normalize(i.normal);
                float3 t = normalize(i.tangent.xyz);
                float3 b = cross(n,t)*i.tangent.w;
                float3 view = normalize(_WorldSpaceCameraPos-i.world);
                float3 key = normalize(float3(.42,.42,-.4)-i.world);
                float foam = smoothstep(.42,.79,base.g);
                float3 micro = normalize(n + (detail.x*t+detail.y*b)*lerp(.58,1.1,foam));
                float diffuse = saturate(.20+.80*dot(micro,key));
                float thickness = sqrt(saturate(dot(view,n)));
                float depth = smoothstep(.077,.127,i.world.y);
                float3 fruit = base*_Color.rgb * float3(1.12,1.23,1.22);
                float3 scatter = float3(.20,.015,.009)*thickness;
                float3 liquid = (fruit*(.26+.82*diffuse)+scatter)*lerp(.61,1,depth);
                float3 head = base*float3(1,.91,.88)*(.42+.66*diffuse);
                float highlight = pow(saturate(dot(micro,normalize(view+key))),38);
                float rim = pow(1-saturate(dot(view,n)),3);
                float3 color = lerp(liquid,head,foam)+highlight*(.10+.19*foam);
                color += rim * float3(.09,.021,.015);
                return float4(saturate(color),1);
            }
            ENDCG
        }
    }
}
