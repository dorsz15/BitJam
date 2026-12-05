Shader "Custom/ViewportPlayerFog"
{
    Properties
    {
        _FogColor ("Fog Color", Color) = (0.08, 0.1, 0.14, 0.88)
        _PlayerViewportPos ("Player Viewport Pos (XY)", Vector) = (0.5, 0.5, 0, 0)
        _RevealRadius ("Reveal Radius (Viewport)", Range(0.02, 1.0)) = 0.22
        _Softness ("Edge Softness", Range(0.005, 0.5)) = 0.08
        _AspectRatio ("Aspect Ratio (W/H)", Float) = 1.777
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            fixed4 _FogColor;
            float4 _PlayerViewportPos;
            float _RevealRadius;
            float _Softness;
            float _AspectRatio;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 delta = i.uv - _PlayerViewportPos.xy;
                delta.x *= _AspectRatio;

                float dist = length(delta);
                float fogFactor = smoothstep(_RevealRadius, _RevealRadius + _Softness, dist);

                fixed4 col = _FogColor;
                col.a *= fogFactor;
                return col;
            }
            ENDCG
        }
    }
}