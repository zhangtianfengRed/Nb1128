Shader "BadNorthReusable/Unlit/Longship" {
Properties {
 [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
 _PartTex ("Character parts", 2D) = "white" {}
 _PartOffset ("Character parts offset (pixels)", Vector) = (0,128,0,0)
 _Tint ("Tint", Color) = (1,1,1,1)
 _Color ("Hull Color", Color) = (1,1,1,1)
 _HighlightColor ("Selection Color", Color) = (1,1,1,1)
 _Offset ("Offset", Float) = 0
 _Add0 ("Add 0", Float) = 0
 _Add1 ("Add 1", Float) = 0
 _Add2 ("Add 2", Float) = 0
 _Highlight ("Highlight", Float) = 0
 _Highlight1 ("Highlight 1", Float) = 0
}
SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
 Cull Off Lighting Off ZWrite Off
 Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
 struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
 sampler2D _MainTex; sampler2D _PartTex;
 float4 _PartTex_TexelSize; float4 _PartOffset; fixed4 _Tint, _Color, _HighlightColor;
 float _Offset, _Highlight, _Highlight1;
 v2f vert(appdata v) { v2f o; // Portable UI hover: the source animates 0..2.27 offset and selection weights.
 // Original compiled shader is unavailable; use a small local lift, preserving mesh shape.
 v.vertex.y += _Offset * 0.01; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
 fixed4 frag(v2f i):SV_Target {
  fixed4 c=tex2D(_MainTex,i.uv);
  fixed4 tint=i.color; tint.a=1; c *= tint * _Tint * _Color;
  c.rgb = lerp(c.rgb, _HighlightColor.rgb, saturate(_Highlight));
  c.rgb = lerp(c.rgb, fixed3(1,1,1), saturate(_Highlight1));
  return c;
 }
 ENDCG
 }
}

}
