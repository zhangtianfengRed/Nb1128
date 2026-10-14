Shader "BadNorthReusable/Unlit/FlatVoxel" {
Properties {
 [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
 _PartTex ("Character parts", 2D) = "white" {}
 _PartOffset ("Character parts offset (pixels)", Vector) = (0,128,0,0)
 _Tint ("Tint", Color) = (1,1,1,1)
 _BattleTint ("Battle palette", Color) = (1,1,1,1)
 _BattleTintAmount ("Battle palette amount", Range(0,1)) = 0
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
 float4 _PartTex_TexelSize; float4 _PartOffset; fixed4 _Tint;
 fixed4 _BattleTint; float _BattleTintAmount;
 v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
 fixed4 frag(v2f i):SV_Target {
  fixed4 c=tex2D(_MainTex,i.uv);
  fixed4 tint=i.color; tint.a=1;
  fixed4 result=c*tint*_Tint;
  float neutral=dot(result.rgb,fixed3(.299,.587,.114));
  result.rgb=lerp(result.rgb,neutral*_BattleTint.rgb,_BattleTintAmount);
  result.a*=lerp(1,_BattleTint.a,_BattleTintAmount);
  return result;
 }
 ENDCG
 }
}

}
