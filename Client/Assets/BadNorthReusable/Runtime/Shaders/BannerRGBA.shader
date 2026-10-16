Shader "BadNorthReusable/BannerRGBA"
{
 Properties { _MainTex("Flag",2D)="white" {} _Tint("Color",Color)=(1,1,1,1) _BattleTint("Battle Tint",Color)=(1,1,1,1) }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct a {float4 p:POSITION;float2 uv:TEXCOORD0;fixed4 c:COLOR;};
   struct v {float4 p:SV_POSITION;float2 uv:TEXCOORD0;fixed4 c:COLOR;};
   sampler2D _MainTex; fixed4 _Tint,_BattleTint;
   v vert(a i){v o;o.p=UnityObjectToClipPos(i.p);o.uv=i.uv;o.c=i.c;return o;}
   fixed4 frag(v i):SV_Target{fixed4 mask=tex2D(_MainTex,i.uv);
    // PC parts are masks: black silhouette plus half-alpha red BannerField.
    // Portable decode: white cloth, selected-color field, contrasting infoSprite.
    fixed field=saturate(mask.r*2);
    fixed3 cloth=lerp(fixed3(1,1,1),_Tint.rgb,field);
    fixed3 emblem=lerp(_Tint.rgb,fixed3(1,1,1),field);
    return fixed4(lerp(cloth,emblem,saturate(mask.g))*i.c.rgb*_BattleTint.rgb,
                  mask.a*i.c.a*_Tint.a*_BattleTint.a);}
   ENDCG
  }
 }
}
