Shader "BadNorthReusable/ColorBlockSprite"
{
 Properties {
  [PerRendererData] _MainTex("Original alpha",2D)="white" {}
  _BlockRGB("New independent RGB",2D)="white" {}
  _Tint("Tint",Color)=(1,1,1,1)
  _RespectVertexAlpha("Respect vertex alpha",Float)=0
  _BattleTint("Battle palette",Color)=(1,1,1,1)
  _BattleTintAmount("Battle amount",Range(0,1))=0
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct a {float4 p:POSITION;float2 uv:TEXCOORD0;fixed4 c:COLOR;};
   struct v {float4 p:SV_POSITION;float2 uv:TEXCOORD0;fixed4 c:COLOR;};
   sampler2D _MainTex,_BlockRGB;fixed4 _Tint,_BattleTint;float _RespectVertexAlpha,_BattleTintAmount;
   v vert(a i){v o;o.p=UnityObjectToClipPos(i.p);o.uv=i.uv;o.c=i.c;return o;}
   fixed4 frag(v i):SV_Target {
    fixed3 rgb=tex2D(_BlockRGB,i.uv).rgb;
    fixed alpha=tex2D(_MainTex,i.uv).a*_Tint.a*lerp(1,i.c.a,_RespectVertexAlpha);
    float neutral=dot(rgb,fixed3(.299,.587,.114));rgb=lerp(rgb,neutral*_BattleTint.rgb,_BattleTintAmount);
    return fixed4(rgb,alpha*lerp(1,_BattleTint.a,_BattleTintAmount));
   }
   ENDCG
  }
 }
}
