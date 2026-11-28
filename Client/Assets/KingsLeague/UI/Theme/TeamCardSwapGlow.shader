Shader "UI/TeamCardSwapGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct VertexInput
            {
                float4 position : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 localPosition : TEXCOORD1;
            };

            float4 _ClipRect;

            Varyings vert(VertexInput input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                output.uv = input.uv;
                output.localPosition = input.position.xy;
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                // The 320 x 420 card has a 20-unit margin on all sides of the glow quad.
                float2 fromCenter = abs((input.uv - 0.5) * float2(360.0, 460.0));
                float2 edge = fromCenter - float2(160.0, 210.0);
                float chamfer = (edge.x + edge.y + 12.0) * 0.7071;
                float distance = max(max(edge.x, edge.y), chamfer);

                float outside = smoothstep(-1.0, 1.2, distance);
                float rim = outside * (1.0 - smoothstep(5.8, 7.4, distance));
                float halo = outside * (1.0 - smoothstep(5.0, 19.5, distance));
                float pulse = 0.87 + 0.13 * sin(_Time.y * 4.0);
                fixed3 color = lerp(input.color.rgb, fixed3(1, 1, 1), 0.27 * rim);
                fixed alpha = saturate(rim + halo * 0.68 * pulse) * input.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(input.localPosition, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha - 0.001);
                #endif
                return fixed4(color, alpha);
            }
            ENDCG
        }
    }
}
