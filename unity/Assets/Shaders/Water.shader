// 水面：菲涅尔 + 低频波纹调制的半透明水体
Shader "COVE/Water"
{
    Properties
    {
        _Color ("Deep Color", Color) = (0.09,0.22,0.30,1)
        _Shallow ("Shallow Color", Color) = (0.18,0.40,0.48,1)
        _Wave ("Wave", 2D) = "white" {}
        _Smooth ("Smoothness", Range(0,1)) = 0.92
        _Alpha ("Alpha", Range(0,1)) = 0.86
        _WaveScale ("Wave Scale", Float) = 0.05
        _Speed ("Speed", Float) = 0.03
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0
        #pragma skip_variants SHADOWS_SCREEN SHADOWS_SOFT LIGHTMAP_ON DYNAMICLIGHTMAP_ON DIRLIGHTMAP_COMBINED DIRLIGHTMAP_SEPARATE LIGHTMAP_SHADOW_MIXING SHADOWS_SHADOWMASK FOG_EXP FOG_EXP2 _DETAIL_MULX2 _PARALLAXMAP _SPECULARHIGHLIGHTS_OFF _GLOSSYREFLECTIONS_OFF INSTANCING_ON
        #pragma only_renderers gles3

        sampler2D _Wave;
        fixed4 _Color, _Shallow;
        half _Smooth, _Alpha, _WaveScale, _Speed;

        struct Input { float3 worldPos; float3 viewDir; float3 worldNormal; INTERNAL_DATA };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 wn = WorldNormalVector(IN, float3(0,0,1));
            float2 uv = IN.worldPos.xz * _WaveScale;
            float w1 = tex2D(_Wave, uv + _Time.y * _Speed).r;
            float w2 = tex2D(_Wave, uv * 1.7 - _Time.y * _Speed * 1.3).r;
            float w = (w1 + w2) * 0.5;
            float fres = pow(saturate(1.0 - dot(normalize(IN.viewDir), wn)), 3.0);
            float3 alb = lerp(_Color.rgb, _Shallow.rgb, w * 0.7 + fres * 0.6);
            o.Albedo = alb;
            o.Smoothness = _Smooth * (0.85 + w * 0.15);
            o.Metallic = 0.15;
            o.Alpha = saturate(_Alpha + fres * 0.12);
        }
        ENDCG
    }
    FallBack "Transparent/Diffuse"
}
