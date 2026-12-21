Shader "LayerLatte/CoachSpotlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Mode ("Mode", Float) = 0
        [HideInInspector] _Compare ("Stencil comparison", Float) = 8
        [HideInInspector] _Pass ("Stencil operation", Float) = 0
        [HideInInspector] _WriteMask ("Stencil write mask", Float) = 0
        [HideInInspector] _Channels ("Color channels", Float) = 15
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "CanUseSpriteAtlas" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_Channels]

        Stencil
        {
            Ref 128
            ReadMask 128
            WriteMask [_WriteMask]
            Comp [_Compare]
            Pass [_Pass]
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Mode;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            Varyings vert(appdata_full input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy;
                output.color = input.color;
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                if (_Mode < 0.5)
                {
                    clip(tex2D(_MainTex, input.uv).a - 0.12);
                    return 0;
                }
                if (_Mode < 1.5) return input.color;
                if (_Mode < 2.5) return 0;

                float2 dx = ddx(input.uv) * 2.3;
                float2 dy = ddy(input.uv) * 2.3;
                half horizontal = max(tex2D(_MainTex, input.uv + dx).a, tex2D(_MainTex, input.uv - dx).a);
                half vertical = max(tex2D(_MainTex, input.uv + dy).a, tex2D(_MainTex, input.uv - dy).a);
                float2 diagonal = (dx + dy) * 0.7071;
                float2 other = (dx - dy) * 0.7071;
                half diagonalA = max(tex2D(_MainTex, input.uv + diagonal).a, tex2D(_MainTex, input.uv - diagonal).a);
                half diagonalB = max(tex2D(_MainTex, input.uv + other).a, tex2D(_MainTex, input.uv - other).a);
                half edge = max(max(horizontal, vertical), max(diagonalA, diagonalB));
                return fixed4(input.color.rgb, input.color.a * smoothstep(0.10, 0.54, edge));
            }
            ENDCG
        }
    }
}
