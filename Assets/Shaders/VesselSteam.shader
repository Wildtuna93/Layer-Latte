Shader "LayerLatte/VesselSteam"
{
    Properties
    {
        [PerRendererData] _MainTex ("Graphic", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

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
                float y = input.uv.y;
                float center = 0.5 + sin(y * 6.0 - _Time.y * 1.7) * (0.07 + 0.10 * y);
                float distanceToCenter = abs(input.uv.x - center);
                float thickness = lerp(0.075, 0.15, y);
                float core = 1.0 - smoothstep(thickness * 0.25, thickness, distanceToCenter);
                float haze = 1.0 - smoothstep(thickness * 0.70, thickness * 1.9, distanceToCenter);
                float taper = smoothstep(0.0, 0.15, y) * (1.0 - smoothstep(0.56, 1.0, y));
                float flowing = 0.82 + 0.18 * sin(y * 13.0 - _Time.y * 2.2);
                float3 color = lerp(float3(0.53, 0.47, 0.41), input.color.rgb, core);
                return fixed4(color, (haze * 0.24 + core * 0.64) * taper * flowing * input.color.a);
            }
            ENDCG
        }
    }
}
