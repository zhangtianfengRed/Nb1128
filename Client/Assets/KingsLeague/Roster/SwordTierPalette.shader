Shader "NumberBattle/Sword Tier Palette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cloth ("Cloth Palette", Color) = (0.5,0.85,0.82,1)
        _Metal ("Metal Palette", Color) = (0.94,0.98,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment PaletteFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            float4 _Cloth;
            float4 _Metal;

            fixed4 PaletteFragment(v2f input) : SV_Target
            {
                fixed4 source = SampleSpriteTexture(input.texcoord);
                float value = max(source.r, max(source.g, source.b));
                float clothMask = smoothstep(0.035, 0.17, min(source.r, source.b) - source.g);
                float cool = source.b - source.r;
                float metalMask = smoothstep(0.30, 0.62, value)
                    * (1.0 - smoothstep(0.025, 0.15, -cool))
                    * (1.0 - clothMask);
                float3 recolored = lerp(source.rgb, _Cloth.rgb * value, clothMask);
                recolored = lerp(recolored, _Metal.rgb * value, metalMask * 0.72);
                fixed4 result = fixed4(recolored, source.a) * input.color;
                result.rgb *= result.a;
                return result;
            }
            ENDCG
        }
    }
}
