// See-through tinted glass for the multiplier gates: a dark-blue tint that gets lighter and more
// solid towards its edges (fresnel) and towards the bottom, like the glass tubs in the reference.
// _Flash brightens it for a moment when units run through.
Shader "Playable/Glass"
{
    Properties
    {
        _Color ("Tint", Color) = (0.05, 0.25, 0.65, 0.45)
        _RimColor ("Rim", Color) = (0.55, 0.95, 1, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.2
        _BottomGlow ("Bottom Glow", Range(0, 1)) = 0.55
        _Flash ("Flash", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _RimColor;
            half _RimPower;
            half _BottomGlow;
            half _Flash;

            struct v2f
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                half3 view : TEXCOORD1;
                half2 uv : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = WorldSpaceViewDir(v.vertex);
                o.uv = v.texcoord.xy;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                half ndv = saturate(dot(normalize(i.normal), normalize(i.view)));
                half rim = pow(1.0 - ndv, _RimPower);
                half bottom = pow(saturate(1.0 - i.uv.y), 3.0) * _BottomGlow;
                half top = pow(saturate(i.uv.y), 8.0) * 0.6;
                fixed4 c = _Color;
                c.rgb = c.rgb + _RimColor.rgb * (rim + bottom + top) + _Flash * 0.7;
                c.a = saturate(_Color.a + rim * 0.45 + bottom * 0.6 + top * 0.5 + _Flash * 0.35);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    FallBack Off
}
