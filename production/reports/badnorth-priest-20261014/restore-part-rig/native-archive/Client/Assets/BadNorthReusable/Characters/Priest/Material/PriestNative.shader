Shader "BadNorthReusable/Priest/NativeEncoded"
{
    Properties
    {
        [PerRendererData] _MainTex ("Encoded sprite", 2D) = "white" {}
        _ColorTex ("Priest RGB only, complete 128 domain", 2D) = "white" {}
        _PartTex ("Original shape SDF", 2D) = "white" {}
        _PartOffset ("Parts offset in pixels", Vector) = (0,128,0,0)
        _PartTexTiling ("Parts lookup scale in pixels", Vector) = (128,128,1,1)
        _Tint ("Tint", Color) = (1,1,1,1)
        _BattleTint ("Battle palette", Color) = (1,1,1,1)
        _BattleTintAmount ("Battle palette amount", Range(0,1)) = 0
        _LineWidth ("SDF edge width", Float) = 1
        _AAFactor ("SDF antialiasing", Float) = 0
    }
    SubShader
    {
        // Battle sprites share the project's transparent SortingGroup pipeline.
        // An opaque/cutout queue renders before the map and bypasses its 2D order.
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex, _PartTex, _ColorTex;
            float4 _MainTex_TexelSize, _PartTex_TexelSize, _PartOffset, _PartTexTiling;
            float _LineWidth, _AAFactor;
            fixed4 _Tint;
            fixed4 _BattleTint;
            float _BattleTintAmount;
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            float SdfCoverage(float distance, float width)
            {
                // Decompiled original thresholds with hover=0: two separate SDF masks.
                float edge = saturate(0.5 - width * (_AAFactor + 1) * 0.5 * _LineWidth);
                float low = max(0, edge * (1 - width));
                float high = min(1, edge + width * (1 - edge));
                return saturate((distance - low) / max(high - low, 0.00001));
            }
            fixed4 frag(v2f i):SV_Target
            {
                float4 encoded = tex2D(_MainTex, i.uv);
                float2 partUV = (_PartOffset.xy + encoded.rg * _PartTexTiling.xy) * _PartTex_TexelSize.xy;
                fixed4 part = tex2D(_PartTex, partUV);
                float mainPixels = i.uv.x / _MainTex_TexelSize.x;
                float mainDerivative = abs(ddx(mainPixels)) + abs(ddy(mainPixels));
                float partPixels = partUV.x / _PartTex_TexelSize.x;
                float partDerivative = abs(ddx(partPixels)) + abs(ddy(partPixels));
                float mainWidth = max(0.01, mainDerivative * 0.1);
                float partWidth = max(0.01, max(partDerivative * 0.1, mainDerivative * 0.001));
                float alpha = SdfCoverage(encoded.a, mainWidth) * SdfCoverage(part.a, partWidth) * _Tint.a * i.color.a;
                clip(alpha - 0.01);
                // New image alpha never affects native shape. Full RG domain includes edge pixels beyond x64.
                fixed3 color = tex2D(_ColorTex, encoded.rg).rgb;
                fixed3 rgb = color * (1 + encoded.b) * _Tint.rgb * i.color.rgb;
                float neutral = dot(rgb, fixed3(.299, .587, .114));
                rgb = lerp(rgb, neutral * _BattleTint.rgb, _BattleTintAmount);
                return fixed4(rgb, alpha * lerp(1, _BattleTint.a, _BattleTintAmount));
            }
            ENDCG
        }
    }
}
