// 三平面世界坐标贴图：任意大小的立方体/球体都有统一纹理比例，适合程序化建筑
Shader "COVE/WorldUV"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Scale ("World Tiling", Float) = 0.3
        _Glossiness ("Smoothness", Range(0,1)) = 0.2
        _Metallic ("Metallic", Range(0,1)) = 0
        _DirtTex ("Grime", 2D) = "white" {}
        _DirtAmount ("Grime Amount", Range(0,1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0
        #pragma skip_variants SHADOWS_SCREEN SHADOWS_SOFT LIGHTMAP_ON DYNAMICLIGHTMAP_ON DIRLIGHTMAP_COMBINED DIRLIGHTMAP_SEPARATE LIGHTMAP_SHADOW_MIXING SHADOWS_SHADOWMASK FOG_EXP FOG_EXP2 _DETAIL_MULX2 _PARALLAXMAP _SPECULARHIGHLIGHTS_OFF _GLOSSYREFLECTIONS_OFF INSTANCING_ON
        #pragma only_renderers gles3

        sampler2D _MainTex, _DirtTex;
        fixed4 _Color;
        half _Scale, _Glossiness, _Metallic, _DirtAmount;

        struct Input { float3 worldPos; float3 worldNormal; INTERNAL_DATA };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 wn = WorldNormalVector(IN, float3(0,0,1));
            float3 bw = abs(wn);
            bw = pow(bw, 3.0);
            bw /= max(1e-4, bw.x + bw.y + bw.z);

            float3 p = IN.worldPos * _Scale;
            float3 cx = tex2D(_MainTex, p.zy).rgb;
            float3 cy = tex2D(_MainTex, p.xz).rgb;
            float3 cz = tex2D(_MainTex, p.xy).rgb;
            float3 alb = cx * bw.x + cy * bw.y + cz * bw.z;

            float2 duv = float2(IN.worldPos.x, IN.worldPos.z) * 0.05 + float2(IN.worldPos.y * 0.015, IN.worldPos.y * 0.013);
            float g = tex2D(_DirtTex, duv).r;
            float low = saturate(0.5 - IN.worldPos.y * 0.015);
            float wall = saturate(1.0 - abs(wn.y));
            alb *= lerp(1.0, 0.5, saturate(g * _DirtAmount * (0.25 + wall * 0.75) + low * 0.3 * wall));

            o.Albedo = alb * _Color.rgb;
            o.Smoothness = _Glossiness;
            o.Metallic = _Metallic;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
