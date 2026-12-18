// Sprite cây lay nhẹ: gốc đứng yên, càng lên cao càng đung đưa. Mỗi cây lệch nhịp theo vị trí.
Shader "Freshman/TreeSway"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Amplitude ("Amplitude", Float) = 0.07
        _Speed ("Speed", Float) = 1.3
        _TrunkHeight ("Trunk Height", Float) = 0.9
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" "DisableBatching"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            fixed4 _Color;
            float _Amplitude, _Speed, _TrunkHeight;

            v2f vert(appdata v)
            {
                v2f o;
                float3 origin = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                float weight = saturate((v.vertex.y - _TrunkHeight) / 2.5);
                float phase = _Time.y * _Speed + origin.x * 0.7 + origin.y * 1.3;
                v.vertex.x += (sin(phase) + 0.35 * sin(phase * 2.3)) * _Amplitude * weight;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
