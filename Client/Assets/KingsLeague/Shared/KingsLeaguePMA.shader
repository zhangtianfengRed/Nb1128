Shader "KingsLeague/Spine36 PMA" {
    Properties {
        [PerRendererData] _MainTex ("Atlas", 2D) = "white" {}
        [HideInInspector] _SrcBlend ("Source Blend", Float) = 1
        [HideInInspector] _DstBlend ("Destination Blend", Float) = 10
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Lighting Off
        Blend [_SrcBlend] [_DstBlend]
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 dark:TEXCOORD1; fixed4 color:COLOR; };
            struct v2f { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float4 dark:TEXCOORD1; fixed4 color:COLOR; };
            v2f vert(appdata v) { v2f o; o.position=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.dark=v.dark; o.color=v.color; return o; }
            fixed4 frag(v2f i):SV_Target {
                fixed4 tex=tex2D(_MainTex,i.uv);
                return fixed4(tex.rgb*i.color.rgb+(tex.a-tex.rgb)*i.dark.rgb,tex.a*i.color.a);
            }
            ENDCG
        }
    }
}
