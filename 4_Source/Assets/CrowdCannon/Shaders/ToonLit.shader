// Simple toon shader for the built-in pipeline (and Luna). It reads the same property names as
// Toony Colors Pro 2's Hybrid shader, so materials made for it keep their colours and ramp.
Shader "Playable/Toon Lit"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Render Face", Float) = 2
        [MainColor] _BaseColor ("Color", Color) = (1,1,1,1)
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        _HColor ("Highlight Color", Color) = (1,1,1,1)
        _SColor ("Shadow Color", Color) = (0.2,0.2,0.2,1)
        _RampThreshold ("Ramp Threshold", Range(0.01,1)) = 0.5
        _RampSmoothing ("Ramp Smoothing", Range(0.001,1)) = 0.5
        _Emission ("Emission", Color) = (0,0,0,1)
        _Cutoff ("Alpha Cutoff (0 = off)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }
            Cull [_Cull]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            #include "ToonCore.cginc"
            ENDCG
        }
    }
    Fallback "VertexLit"
}
