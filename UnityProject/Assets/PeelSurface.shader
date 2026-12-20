Shader "Peel/Surface"
{
    Properties
    {
        _Glossiness ("Smoothness", Range(0,1)) = 0.18
        _Film ("Film", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        half _Glossiness;
        half _Film;
        struct Input { float4 color : COLOR; float3 worldPos; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float grain = sin(IN.worldPos.x*15.3 + sin(IN.worldPos.z*6.7))*sin(IN.worldPos.z*19.1);
            float bands = sin((IN.worldPos.x+IN.worldPos.z*.23)*5.5);
            float fade = 1-saturate(length(fwidth(IN.worldPos))*3);
            o.Albedo = IN.color.rgb * (1 + fade*(grain*.035 + _Film*bands*.025));
            o.Smoothness = _Glossiness;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
