// 传送门屏幕：不用网格 UV，而是逐像素把世界位置反投影到门后相机的画面上
Shader "Portal/Screen"
{
    Properties
    {
        _MainTex ("Portal Texture", 2D) = "white" {}
        // 给成套的门染一点色，用来区分是哪一对（默认白色 = 不改原有关卡观感）
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        // 画面很暗时（比如门后是一口深井）给门面一点自发光底色，让门自己亮起来
        _Glow ("Glow", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Back
        ZWrite On
        ZTest LEqual

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 worldPos : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4x4 _PortalVP;   // 门后相机的 GPU 投影 × 视图矩阵
            fixed4 _Tint;
            fixed _Glow;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float4 clip = mul(_PortalVP, float4(i.worldPos.xyz, 1.0));

                // 在门后相机背后（理论上不该出现），直接丢弃
                if (clip.w <= 0.0)
                    discard;

                float2 uv = clip.xy / clip.w;
                uv = uv * 0.5 + 0.5;

                // 纹理在屏幕上是否上下翻转（D3D 系）
                #if UNITY_UV_STARTS_AT_TOP
                    uv.y = 1.0 - uv.y;
                #endif

                // 超出门后相机画面范围时钳制到边缘像素。
                // 这一圈会被墙体挡住看不见；不要 discard，
                // 否则边界会和墙洞边缘产生锯齿缝。
                uv = saturate(uv);

                return tex2D(_MainTex, uv) * _Tint + _Tint * _Glow;
            }
            ENDCG
        }
    }

    Fallback Off
}

