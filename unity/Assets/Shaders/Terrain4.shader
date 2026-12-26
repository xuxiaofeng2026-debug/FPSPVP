// 四层地形混合：顶点色 rgba = 草/土/岩/沙 权重
Shader "COVE/Terrain4"
{
    Properties
    {
        _Tex0 ("Grass", 2D) = "white" {}
        _Tex1 ("Dirt", 2D) = "white" {}
        _Tex2 ("Rock", 2D) = "white" {}
        _Tex3 ("Sand", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Scale ("Tiling", Float) = 0.06
        _Glossiness ("Smoothness", Range(0,1)) = 0.08
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _Tex0, _Tex1, _Tex2, _Tex3;
        fixed4 _Color;
        half _Scale, _Glossiness;

        struct Input { float3 worldPos; float3 worldNormal; float4 color : COLOR; INTERNAL_DATA };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.worldPos.xz * _Scale;
            float3 g = tex2D(_Tex0, uv).rgb;
            float3 d = tex2D(_Tex1, uv * 0.6 + 0.37).rgb;
            float3 r = tex2D(_Tex2, uv * 0.75 + IN.worldPos.y * 0.004).rgb;
            float3 s = tex2D(_Tex3, uv * 1.4 + 0.71).rgb;

            float4 w = IN.color;
            w /= max(1e-4, w.x + w.y + w.z + w.w);
            float3 alb = g * w.x + d * w.y + r * w.z + s * w.w;

            o.Albedo = alb * _Color.rgb;
            o.Smoothness = _Glossiness;
            o.Metallic = 0;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
