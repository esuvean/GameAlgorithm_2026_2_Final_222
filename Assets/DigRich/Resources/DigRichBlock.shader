// 삽질부자 블록용 셰이더
// 조명 없이도 입체감이 나도록, 면의 방향(노멀)에 따라 밝기를 바꿉니다.
// 기본(Built-in) / URP 3D / URP 2D 어떤 프로젝트에서도 똑같이 보이도록 UnityCG만 사용합니다.
Shader "DigRich/Block"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            ZWrite On
            ZTest LEqual
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _BaseColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normalWS = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 lightDir = normalize(float3(-0.35, 0.8, -0.55));
                float ndl = saturate(dot(normalize(i.normalWS), lightDir));
                float3 color = _BaseColor.rgb * (0.45 + 0.6 * ndl);
                return float4(color, 1.0);
            }
            ENDCG
        }
    }

    FallBack Off
}
