// 透明墙：单面片 + Cull Off + 菲涅尔边缘。
// 用薄立方体做玻璃时，前后两个面在掠射角下几乎重合，会一帧一帧地抢深度/叠两遍 alpha，
// 看起来就是“一闪一闪”。单面片只有一个图元，不会出现这个问题。
Shader "Portal/Glass"
{
    Properties
    {
        _Color ("Tint", Color) = (0.42, 0.66, 0.80, 0.10)
        _RimColor ("Rim Color", Color) = (0.65, 0.92, 1.0, 0.55)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.2
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        LOD 100
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos       : SV_POSITION;
                float3 worldNrm  : TEXCOORD0;
                float3 viewDir   : TEXCOORD1;
            };

            fixed4 _Color;
            fixed4 _RimColor;
            float  _RimPower;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNrm = UnityObjectToWorldNormal(v.normal);
                o.viewDir = WorldSpaceViewDir(v.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.worldNrm);
                float3 v = normalize(i.viewDir);

                // Cull Off 时两面的法线朝向不同，用 abs 让两面都算作“正对”
                float ndv = saturate(abs(dot(n, v)));
                float fres = pow(1.0 - ndv, _RimPower);

                fixed4 c;
                c.rgb = _Color.rgb;                    // 不受光照，避免和实时阴影打架
                c.rgb = lerp(c.rgb, _RimColor.rgb, fres);
                c.a = saturate(_Color.a + _RimColor.a * fres);
                return c;
            }
            ENDCG
        }
    }

    Fallback Off
}
