Shader "UI/SelectedDeckCardContourGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _GlowColor ("Glow Color", Color) = (0.01, 0.28, 1.00, 1.00)
        _CoreColor ("Core Color", Color) = (0.82, 0.94, 1.00, 1.00)
        _GlowTime ("Glow Time", Float) = 0
        _OutlineWidth ("Outline Width", Range(0.5, 6.0)) = 4.0
        _LineStrength ("Line Strength", Range(0.1, 1.0)) = 0.95
        _HaloStrength ("Halo Strength", Range(0.0, 1.0)) = 0.32
        _HaloSpread ("Halo Spread", Range(1.0, 6.0)) = 3.6
        _BreathAmplitude ("Breath Amplitude", Range(0.0, 0.5)) = 0.34
        [HideInInspector] _SpriteUVRect ("Sprite UV Rect", Vector) = (0,0,1,1)
        [HideInInspector] _GlowUVScaleOffset ("Glow UV Scale Offset", Vector) = (1,1,0,0)
        [HideInInspector] _SourceSize ("Source Size", Vector) = (1,1,0,0)
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [HideInInspector] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            Name "CardContourGlow"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 texcoord : TEXCOORD0; float4 worldPosition : TEXCOORD1; };
            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _GlowColor;
            fixed4 _CoreColor;
            float _GlowTime;
            float _OutlineWidth;
            float _LineStrength;
            float _HaloStrength;
            float _HaloSpread;
            float _BreathAmplitude;
            float4 _SpriteUVRect;
            float4 _GlowUVScaleOffset;
            float4 _SourceSize;
            float4 _ClipRect;
            v2f vert(appdata_t v) { v2f o; o.worldPosition = v.vertex; o.vertex = UnityObjectToClipPos(o.worldPosition); o.texcoord = v.texcoord; o.color = v.color * _Color; return o; }
            float SampleAlpha(float2 sourceUV)
            {
                float inside = step(0.0, sourceUV.x) * step(sourceUV.x, 1.0) * step(0.0, sourceUV.y) * step(sourceUV.y, 1.0);
                float2 textureUV = _SpriteUVRect.xy + saturate(sourceUV) * _SpriteUVRect.zw;
                return tex2D(_MainTex, textureUV).a * inside;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 quadUV = (i.texcoord - _SpriteUVRect.xy) / max(_SpriteUVRect.zw, float2(0.000001, 0.000001));
                float2 sourceUV = quadUV * _GlowUVScaleOffset.xy + _GlowUVScaleOffset.zw;
                float center = SampleAlpha(sourceUV);
                float2 stepUV = _OutlineWidth / max(_SourceSize.xy, float2(1.0, 1.0));
                float north = SampleAlpha(sourceUV + float2(0, stepUV.y));
                float south = SampleAlpha(sourceUV - float2(0, stepUV.y));
                float east = SampleAlpha(sourceUV + float2(stepUV.x, 0));
                float west = SampleAlpha(sourceUV - float2(stepUV.x, 0));
                float northEast = SampleAlpha(sourceUV + stepUV);
                float southWest = SampleAlpha(sourceUV - stepUV);
                float northWest = SampleAlpha(sourceUV + float2(-stepUV.x, stepUV.y));
                float southEast = SampleAlpha(sourceUV + float2(stepUV.x, -stepUV.y));
                float maxNeighbor = max(max(max(north, south), max(east, west)), max(max(northEast, southWest), max(northWest, southEast)));
                float minNeighbor = min(min(min(north, south), min(east, west)), min(min(northEast, southWest), min(northWest, southEast)));
                float contour = smoothstep(0.01, 0.22, saturate(max(maxNeighbor - center, center - minNeighbor)));
                float2 haloStepUV = stepUV * _HaloSpread;
                float haloNorth = SampleAlpha(sourceUV + float2(0, haloStepUV.y));
                float haloSouth = SampleAlpha(sourceUV - float2(0, haloStepUV.y));
                float haloEast = SampleAlpha(sourceUV + float2(haloStepUV.x, 0));
                float haloWest = SampleAlpha(sourceUV - float2(haloStepUV.x, 0));
                float haloNorthEast = SampleAlpha(sourceUV + haloStepUV);
                float haloSouthWest = SampleAlpha(sourceUV - haloStepUV);
                float haloNorthWest = SampleAlpha(sourceUV + float2(-haloStepUV.x, haloStepUV.y));
                float haloSouthEast = SampleAlpha(sourceUV + float2(haloStepUV.x, -haloStepUV.y));
                float haloMaxNeighbor = max(max(max(haloNorth, haloSouth), max(haloEast, haloWest)), max(max(haloNorthEast, haloSouthWest), max(haloNorthWest, haloSouthEast)));
                float haloMinNeighbor = min(min(min(haloNorth, haloSouth), min(haloEast, haloWest)), min(min(haloNorthEast, haloSouthWest), min(haloNorthWest, haloSouthEast)));
                float softContour = smoothstep(0.008, 0.25, saturate(max(haloMaxNeighbor - center, center - haloMinNeighbor)));
                float breathing = (1.0 - _BreathAmplitude) + _BreathAmplitude * (0.5 + 0.5 * sin(_GlowTime * 6.2831853 / 1.45));
                float lineAlpha = contour * breathing;
                float haloAlpha = softContour * _HaloStrength * (0.7 + 0.3 * breathing);
                float finalAlpha = saturate(lineAlpha * _LineStrength + haloAlpha);
                // White-hot core -> blue main line -> wide halo: contour center lerps
                // toward CoreColor for brightness while edges keep the blue GlowColor.
                float coreMix = saturate(contour * 1.35);
                fixed3 rgb = lerp(_GlowColor.rgb, _CoreColor.rgb, coreMix);
                fixed4 color = fixed4(rgb, finalAlpha) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
