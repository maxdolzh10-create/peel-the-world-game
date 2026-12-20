Shader "Peel/Surface"
{
    Properties
    {
        _Glossiness ("Smoothness", Range(0,1)) = 0.18
        _Film ("Film", Float) = 0
        _Ground ("Ground", Float) = 0
        _DetailTex ("Surface detail", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        half _Glossiness, _Film, _Ground;
        sampler2D _DetailTex;
        struct Input { float4 color : COLOR; float3 worldPos; float3 worldNormal; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.worldPos;
            float3 detail;
            float3 fine;
            if (_Ground > 0.5 || _Film > 0.5)
            {
                detail = tex2D(_DetailTex, p.xz * 0.065).rgb;
                fine = tex2D(_DetailTex, p.xz * 0.61).rgb;
            }
            else
            {
                float3 w = pow(max(abs(IN.worldNormal), 0.0001), 4.0);
                w /= max(0.0001, w.x + w.y + w.z);
                detail = tex2D(_DetailTex, p.yz * 0.19).rgb * w.x
                       + tex2D(_DetailTex, p.xz * 0.19).rgb * w.y
                       + tex2D(_DetailTex, p.xy * 0.19).rgb * w.z;
                fine = detail;
            }
            float variation = (detail.r - 0.5) * 0.40 + (fine.g - 0.5) * 0.22;
            float3 color = IN.color.rgb * (1.0 + variation);
            if (_Ground > 0.5)
            {
                color *= lerp(float3(0.89,0.96,0.80), float3(1.09,1.02,0.96), detail.g);
                color += (fine.b - 0.5) * 0.025;
            }
            if (_Film > 0.5)
            {
                float streak = sin(p.x * 26 + p.z * 5 + detail.r * 9);
                float fade = 1 - saturate(length(fwidth(p)) * 5);
                color += fade * streak * 0.012;
            }
            o.Albedo = max(color, 0.0);
            o.Smoothness = saturate(_Glossiness + (detail.g - 0.5) * 0.12);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
