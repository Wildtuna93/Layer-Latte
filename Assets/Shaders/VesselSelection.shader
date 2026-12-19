Shader "LayerLatte/VesselSelection"
{
    Properties
    {
        [PerRendererData] _MainTex ("Vessel Sprite", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "CanUseSpriteAtlas" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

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

            half Expand(float2 uv, float radius)
            {
                float2 stepUV = _MainTex_TexelSize.xy * radius;
                half horizontal = max(tex2D(_MainTex, uv + float2(stepUV.x, 0)).a,
                                      tex2D(_MainTex, uv - float2(stepUV.x, 0)).a);
                half vertical = max(tex2D(_MainTex, uv + float2(0, stepUV.y)).a,
                                    tex2D(_MainTex, uv - float2(0, stepUV.y)).a);
                float2 diagonal = stepUV * 0.7071;
                half slash = max(tex2D(_MainTex, uv + diagonal).a, tex2D(_MainTex, uv - diagonal).a);
                diagonal.y = -diagonal.y;
                half backslash = max(tex2D(_MainTex, uv + diagonal).a, tex2D(_MainTex, uv - diagonal).a);
                return max(max(horizontal, vertical), max(slash, backslash));
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                half core = max(tex2D(_MainTex, input.uv).a, Expand(input.uv, 1.65));
                half halo = max(core, Expand(input.uv, 3.55));
                return fixed4(input.color.rgb, input.color.a * (core * 0.86 + (halo - core) * 0.25));
            }
            ENDCG
        }
    }
}
