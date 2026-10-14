Shader "BadNorthReusable/Priest/SpriteRGBA"
{
 Properties {
  [PerRendererData] _MainTex ("RGBA part", 2D) = "white" {}
  _Tint ("Tint", Color) = (1,1,1,1)
  _BattleTint ("Battle palette", Color) = (1,1,1,1)
  _BattleTintAmount ("Battle palette amount", Range(0,1)) = 0
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
  Cull Off Lighting Off ZWrite Off
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   sampler2D _MainTex;
   fixed4 _Tint, _BattleTint;
   float _BattleTintAmount;
   v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
   fixed4 frag(v2f i):SV_Target {
    fixed4 result=tex2D(_MainTex,i.uv)*i.color*_Tint;
    float neutral=dot(result.rgb,fixed3(.299,.587,.114));
    result.rgb=lerp(result.rgb,neutral*_BattleTint.rgb,_BattleTintAmount);
    result.a*=lerp(1,_BattleTint.a,_BattleTintAmount);
    return result;
   }
   ENDCG
  }
 }
}
