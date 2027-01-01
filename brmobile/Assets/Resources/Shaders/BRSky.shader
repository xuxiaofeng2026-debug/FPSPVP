Shader "BR/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.16,0.38,0.68,1)
        _Mid ("Mid", Color) = (0.60,0.76,0.90,1)
        _Bot ("Bot", Color) = (0.80,0.84,0.82,1)
        _SunCol ("Sun", Color) = (1,0.94,0.78,1)
        _SunDir ("SunDir", Vector) = (0.4,0.5,0.3,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Top, _Mid, _Bot, _SunCol;
            float4 _SunDir;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                fixed3 c = lerp(_Bot.rgb, _Mid.rgb, smoothstep(-0.08, 0.30, d.y));
                c = lerp(c, _Top.rgb, smoothstep(0.18, 0.85, d.y));
                float sd = saturate(dot(d, normalize(_SunDir.xyz)));
                c += _SunCol.rgb * pow(sd, 220.0) * 1.2;
                c += _SunCol.rgb * pow(sd, 8.0) * 0.16;
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
