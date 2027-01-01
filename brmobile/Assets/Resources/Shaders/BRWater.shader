Shader "BR/Water"
{
    Properties
    {
        _Color ("Shallow", Color) = (0.20,0.45,0.58,0.78)
        _Deep ("Deep", Color) = (0.07,0.20,0.30,0.94)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            fixed4 _Color, _Deep;
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wpos : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewDir = _WorldSpaceCameraPos - o.wpos;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y;
                float w = sin(i.wpos.x * 0.28 + t * 1.1) * 0.5 + sin(i.wpos.z * 0.34 - t * 0.85) * 0.5;
                float w2 = sin((i.wpos.x + i.wpos.z) * 0.16 + t * 0.6);
                float3 v = normalize(i.viewDir);
                float fres = pow(1.0 - saturate(v.y), 3.0);
                float k = saturate(0.5 + w * 0.10 + w2 * 0.10);
                fixed3 c = lerp(_Deep.rgb, _Color.rgb, k);
                c += fixed3(0.06, 0.07, 0.07) * saturate(w * 0.5 + 0.5) * 0.6;
                c = lerp(c, fixed3(0.72, 0.80, 0.86), fres * 0.55);
                fixed4 o = fixed4(c, lerp(_Deep.a, _Color.a, k));
                UNITY_APPLY_FOG(i.fogCoord, o);
                return o;
            }
            ENDCG
        }
    }
    Fallback Off
}
