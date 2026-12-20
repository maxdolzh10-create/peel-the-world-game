Shader "Peel/Ocean"
{
    Properties
    {
        _DetailTex ("Surface detail", 2D) = "gray" {}
        _DeepColor ("Deep water", Color) = (0.035,0.27,0.38,1)
        _ShallowColor ("Shallow water", Color) = (0.09,0.65,0.61,1)
        _IslandHalf ("Island radius", Float) = 72
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert fullforwardshadows
        #pragma target 3.0
        sampler2D _DetailTex;
        fixed4 _DeepColor, _ShallowColor;
        float _IslandHalf;
        struct Input { float3 worldPos; };
        float Wave(float2 p, float t)
        {
            return sin(dot(p,float2(.095,.06)) + t*.65)*.10
                 + sin(dot(p,float2(-.08,.14)) + t*.48)*.06;
        }
        void vert(inout appdata_full v)
        {
            v.vertex.y += Wave(v.vertex.xz, _Time.y);
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 p = IN.worldPos.xz;
            float t = _Time.y;
            float a = dot(p,float2(.095,.06)) + t*.65;
            float b = dot(p,float2(-.08,.14)) + t*.48;
            float2 slope = cos(a)*float2(.095,.06)*.10 + cos(b)*float2(-.08,.14)*.06;
            float nearWave = 1-smoothstep(30,100,distance(_WorldSpaceCameraPos.xz,p));
            slope += nearWave * (cos(dot(p,float2(1.9,.65))+t*1.1)*float2(1.9,.65)*.018
                   + cos(dot(p,float2(-.9,2.4))+t*.9)*float2(-.9,2.4)*.009);
            o.Normal = normalize(float3(-slope.x,-slope.y,1));
            float distanceToEdge = max(abs(p.x),abs(p.y)) - _IslandHalf;
            float noise = tex2D(_DetailTex,p*.085 + float2(t*.002,0)).r;
            float ripples = tex2D(_DetailTex,p*.32 + float2(0,t*.003)).g;
            float shallow = 1-smoothstep(7,28,distanceToEdge + (noise-.5)*7);
            float3 col = lerp(_DeepColor.rgb,_ShallowColor.rgb,shallow);
            col *= .90 + noise*.16 + ripples*.05;
            float shore = distanceToEdge - 6.5 + (noise-.5)*1.8;
            float foam = 1-smoothstep(.10,.65,abs(shore-sin(t*.65+p.x*.18+p.y*.13)*.38));
            foam += (1-smoothstep(.08,.30,abs(shore-2.0-sin(t*.5+p.x*.14)*.4))) * .34;
            foam *= .62 + ripples*.38;
            float3 view = normalize(_WorldSpaceCameraPos-IN.worldPos);
            float fresnel = pow(1-saturate(view.y),4);
            o.Albedo = lerp(col,float3(.72,.91,.89),saturate(foam));
            o.Emission = float3(.05,.12,.15) * fresnel * (1-foam);
            o.Smoothness = lerp(.82,.34,saturate(foam));
            o.Metallic = .08;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
