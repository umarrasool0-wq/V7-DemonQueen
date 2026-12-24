#ifndef PLAYABLE_TOON_CORE
#define PLAYABLE_TOON_CORE
sampler2D _BaseMap;
float4 _BaseMap_ST;
fixed4 _BaseColor;
fixed4 _HColor;
fixed4 _SColor;
fixed4 _Emission;
half _RampThreshold;
half _RampSmoothing;
half _Cutoff;

struct v2f
{
    float4 pos : SV_POSITION;
    float2 uv : TEXCOORD0;
    half3 normal : TEXCOORD1;
    half3 ambient : TEXCOORD2;
    fixed4 color : COLOR;
    SHADOW_COORDS(3)
    UNITY_FOG_COORDS(4)
};

struct appdata_toon
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float4 texcoord : TEXCOORD0;
    fixed4 color : COLOR;
};

v2f vert(appdata_toon v)
{
    v2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.uv = TRANSFORM_TEX(v.texcoord, _BaseMap);
    o.normal = UnityObjectToWorldNormal(v.normal);
    o.ambient = ShadeSH9(half4(o.normal, 1));
    o.color = v.color;
    TRANSFER_SHADOW(o);
    UNITY_TRANSFER_FOG(o, o.pos);
    return o;
}

fixed4 frag(v2f i) : SV_Target
{
    fixed4 albedo = tex2D(_BaseMap, i.uv) * _BaseColor;
    clip(albedo.a - _Cutoff + 0.0001);
    half3 n = normalize(i.normal);
    half ndl = max(0, dot(n, _WorldSpaceLightPos0.xyz));
    half s = max(_RampSmoothing * 0.5, 0.001);
    half ramp = smoothstep(_RampThreshold - s, _RampThreshold + s, ndl);
    ramp *= SHADOW_ATTENUATION(i);
    half3 lit = lerp(_SColor.rgb, _HColor.rgb, ramp) * _LightColor0.rgb + i.ambient;
    fixed4 c = fixed4(albedo.rgb * lit + _Emission.rgb, albedo.a);
    UNITY_APPLY_FOG(i.fogCoord, c);
    return c;
}
#endif
