Shader "Hidden/HocKyDauTien/TiltShiftDiorama"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _FocusCenterY ("Focus Center Y", Range(0, 1)) = 0.48
        _FocusBandHalf ("Focus Band Half", Range(0.05, 0.5)) = 0.20
        _BlurFeather ("Blur Feather", Range(0.05, 0.5)) = 0.24
        _BlurRadius ("Blur Radius", Range(0, 6)) = 2.6
        _VignetteStrength ("Vignette Strength", Range(0, 0.5)) = 0.14
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    float _FocusCenterY;
    float _FocusBandHalf;
    float _BlurFeather;
    float _BlurRadius;
    float _VignetteStrength;

    struct appdata
    {
        float4 vertex : POSITION;
        float2 uv : TEXCOORD0;
    };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
    };

    v2f vert(appdata v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.uv;
        return o;
    }

    float FocusMask(float y)
    {
        float d = abs(y - _FocusCenterY);
        return smoothstep(_FocusBandHalf, _FocusBandHalf + max(0.001, _BlurFeather), d);
    }

    fixed4 BlurTap(float2 uv, float2 dir)
    {
        float mask = FocusMask(uv.y);
        float2 stepUv = dir * _MainTex_TexelSize.xy * (_BlurRadius * mask);

        static const float w0 = 0.22702703;
        static const float w1 = 0.19459459;
        static const float w2 = 0.12162162;
        static const float w3 = 0.05405405;
        static const float w4 = 0.01621622;

        fixed4 sum = tex2D(_MainTex, uv) * w0;
        sum += (tex2D(_MainTex, saturate(uv + stepUv * 1.0)) + tex2D(_MainTex, saturate(uv - stepUv * 1.0))) * w1;
        sum += (tex2D(_MainTex, saturate(uv + stepUv * 2.0)) + tex2D(_MainTex, saturate(uv - stepUv * 2.0))) * w2;
        sum += (tex2D(_MainTex, saturate(uv + stepUv * 3.0)) + tex2D(_MainTex, saturate(uv - stepUv * 3.0))) * w3;
        sum += (tex2D(_MainTex, saturate(uv + stepUv * 4.0)) + tex2D(_MainTex, saturate(uv - stepUv * 4.0))) * w4;
        return sum;
    }

    fixed4 FragHorizontal(v2f i) : SV_Target
    {
        return BlurTap(i.uv, float2(1.0, 0.0));
    }

    fixed4 FragVertical(v2f i) : SV_Target
    {
        fixed4 col = BlurTap(i.uv, float2(0.0, 1.0));
        float2 centered = i.uv - 0.5;
        float vig = saturate(dot(centered, centered) * 2.4);
        col.rgb *= 1.0 - vig * _VignetteStrength;
        return col;
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment FragHorizontal
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment FragVertical
            ENDCG
        }
    }
}
