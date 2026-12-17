Shader "ROS/Crystal"
{
    Properties
    {
        [Normal] _BumpMap ("Condensação", 2D) = "bump" {}
        _Tint ("Vidro", Color) = (0.95,0.98,1,0.05)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        GrabPass { }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _BumpMap;
            float4 _Tint;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 tangent : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float4 grab : TEXCOORD4;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.tangent = float4(UnityObjectToWorldDir(v.tangent.xyz), v.tangent.w * unity_WorldTransformParams.w);
                o.uv = v.texcoord.xy;
                o.grab = ComputeGrabScreenPos(o.pos);
                return o;
            }

            sampler2D _GrabTexture;

            // Intersect the reflected ray with the rectangular studio emitters.
            float panel(float3 origin, float3 ray, float3 center, float2 size, float aimHeight)
            {
                float3 axis = normalize(center-float3(0,aimHeight,0));
                float3 right = normalize(cross(float3(0,1,0),axis));
                float3 up = cross(axis,right);
                float facing = dot(ray,axis);
                float distanceToPanel = dot(center-origin,axis)/max(.001,facing);
                float3 hit = origin+ray*distanceToPanel-center;
                float2 edge = abs(float2(dot(hit,right),dot(hit,up)))-size*.5;
                return (1-smoothstep(-.009,.009,max(edge.x,edge.y)))*step(.001,facing);
            }
            float studio(float3 p, float3 r)
            {
                float light = panel(p,r,float3(.42,.42,-.40),float2(.30,.30),.12);
                light += .32*panel(p,r,float3(-.05,.62,-.12),float2(.70,.70),.12);
                light += .45*panel(p,r,float3(0,.42,.45),float2(.30,.30),.12);
                light += .76*panel(p,r,float3(-.50,.07,.28),float2(.08,.07),.07);
                light += .71*panel(p,r,float3(-.50,.155,.28),float2(.06,.11),.155);
                light += .60*panel(p,r,float3(-.50,.265,.28),float2(.09,.06),.265);
                light += .98*panel(p,r,float3(.50,.05,.28),float2(.12,.08),.05);
                light += .94*panel(p,r,float3(.50,.14,.28),float2(.09,.13),.14);
                light += .82*panel(p,r,float3(.50,.25,.28),float2(.12,.07),.25);
                return saturate(light);
            }
            float4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 t = normalize(i.tangent.xyz);
                float3 b = cross(n,t)*i.tangent.w;
                float3 detail = UnpackNormal(tex2D(_BumpMap,i.uv));
                n = normalize(n + (detail.x*t+detail.y*b)*.94);
                float3 view = normalize(_WorldSpaceCameraPos-i.world);
                float3 r = reflect(-view,n);
                float rim = pow(1-saturate(dot(view,n)),4);
                float light = studio(i.world,r);
                float2 uv = i.grab.xy/i.grab.w;
                float2 bend = mul((float3x3)UNITY_MATRIX_V,n).xy;
                #if UNITY_UV_STARTS_AT_TOP
                    bend.y = -bend.y;
                #endif
                float ice = step(.2,_Tint.a);
                float stem = (1-ice)*(1-smoothstep(.078,.086,i.world.y));
                float2 offset = bend*(.0016+.011*ice+.008*stem);
                float3 transmitted = tex2D(_GrabTexture,saturate(uv-offset)).rgb;
                float3 warm = float3(1,.98,.96);
                float gloss = pow(saturate(dot(r,normalize(float3(.42,.42,-.4)-i.world))),38);
                if (ice > .5)
                {
                    float3 frost = lerp(transmitted,_Tint.rgb,.32+.21*saturate(n.y));
                    frost += warm*(.32*rim+.33*light+.26*gloss);
                    return float4(saturate(frost),.91);
                }
                float3 glass = transmitted*_Tint.rgb;
                float gradient = pow(saturate(abs(r.x)),14);
                float reflection = .04+.53*rim+.82*light+.15*gloss;
                float3 crystal = lerp(glass,warm,saturate(reflection));
                float caustic = pow(saturate(1-abs(abs(r.x)-.71)),21);
                float3 base = lerp(transmitted*.74,warm,saturate(.035+.31*gradient+.68*caustic+.87*light+.82*rim));
                return float4(lerp(crystal,base,stem),lerp(.83,.97,stem));
            }
            ENDCG
        }
    }
}
