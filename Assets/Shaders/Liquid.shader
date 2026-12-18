Shader "LayerLatte/LiquidUI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _MaskTex ("Mask", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Count ("Count", Float) = 0
        _Top ("Top", Float) = 0
        _Foam ("Foam", Float) = 0
        _Mode ("Mode", Float) = 0
        _Wobble ("Wobble", Float) = 0
        _Freq ("Freq", Float) = 0.03
        _Phase ("Phase", Float) = 0
        _Meniscus ("Meniscus", Float) = 2
        _Seam ("Seam", Float) = 1.6
        _Fluff ("Fluff", Float) = 5
        _C0 ("C0", Color) = (1,1,1,1)
        _C1 ("C1", Color) = (1,1,1,1)
        _C2 ("C2", Color) = (1,1,1,1)
        _C3 ("C3", Color) = (1,1,1,1)
        _C4 ("C4", Color) = (1,1,1,1)
        _S0 ("S0", Float) = 0
        _S1 ("S1", Float) = 0
        _S2 ("S2", Float) = 0
        _S3 ("S3", Float) = 0
        _S4 ("S4", Float) = 0
        _Edge ("Edge", Color) = (1,1,1,1)
        _Accent ("Accent", Color) = (1,1,1,1)
        _B0 ("B0", Vector) = (0,0,0,0)
        _B1 ("B1", Vector) = (0,0,0,0)
        _B2 ("B2", Vector) = (0,0,0,0)
        _B3 ("B3", Vector) = (0,0,0,0)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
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
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
            };

            sampler2D _MainTex;
            sampler2D _MaskTex;
            float4 _Color;
            float _Count, _Top, _Foam, _Mode, _Wobble, _Freq, _Phase, _Meniscus, _Seam, _Fluff;
            float4 _C0, _C1, _C2, _C3, _C4;
            float _S0, _S1, _S2, _S3, _S4;
            float4 _Edge, _Accent;
            float4 _B0, _B1, _B2, _B3;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float LayerY(int idx, float wx)
            {
                float s = _S0;
                if (idx == 1) s = _S1;
                else if (idx == 2) s = _S2;
                else if (idx == 3) s = _S3;
                else if (idx == 4) s = _S4;
                if (idx == (int)_Top && _Foam > 0.5)
                {
                    float fluff = sin(wx * _Freq * 2.6 + 1.3) * 0.62 + sin(wx * _Freq * 5.4 + _Phase) * 0.38;
                    s += fluff * _Fluff;
                }
                return s;
            }

            float4 LayerColor(int idx)
            {
                if (idx == 1) return _C1;
                if (idx == 2) return _C2;
                if (idx == 3) return _C3;
                if (idx == 4) return _C4;
                return _C0;
            }

            float Bubble(float2 p, float4 b)
            {
                if (b.w < 0.02 || b.z < 0.0001) return 0;
                float d = distance(p, b.xy);
                float ring = smoothstep(b.z, b.z * 0.72, d) * smoothstep(b.z * 0.28, b.z * 0.58, d);
                float core = smoothstep(b.z * 0.42, 0, d);
                return saturate(ring * 0.9 + core * 0.25) * b.w;
            }

            float Hash(float2 cell)
            {
                return frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                if (_Count < 0.5) discard;
                float mask = tex2D(_MaskTex, IN.uv).a;
                if (mask < 0.05) discard;

                float y = IN.world.y + sin(IN.world.x * _Freq + _Phase) * _Wobble;
                int found = -1;
                float surf = 0;
                float prev = -100000;
                for (int layer = 0; layer < 5; layer++)
                {
                    if (layer >= (int)_Count) break;
                    float s = LayerY(layer, IN.world.x);
                    if (y <= s)
                    {
                        found = layer;
                        surf = s;
                        break;
                    }
                    prev = s;
                }
                if (found < 0) discard;

                float4 col = LayerColor(found);
                if (found > 0)
                {
                    float seam = saturate(1.0 - (y - prev) / max(_Seam, 0.0001));
                    float3 other = LayerColor(found - 1).rgb;
                    col.rgb = lerp(col.rgb, (col.rgb + other) * 0.5, seam);
                }

                float lip = saturate(1.0 - (surf - y) / max(_Meniscus, 0.0001));
                col.rgb = lerp(col.rgb, saturate(col.rgb + 0.42), lip * 0.9);

                if (found == (int)_Top)
                {
                    if (_Mode < 0.5)
                    {
                        float crema = saturate(1.0 - (surf - y) / max(_Meniscus * 5.5, 0.0001));
                        col.rgb = lerp(col.rgb, _Accent.rgb, crema * 0.72);
                    }
                    else if (_Mode > 2.5 && _Mode < 3.5)
                    {
                        float scale = max(_Meniscus * 7.0, 0.001);
                        float2 cell = floor(IN.world.xy / scale);
                        float2 local = frac(IN.world.xy / scale) - 0.5;
                        if (Hash(cell) > 0.74 && dot(local, local) < 0.11)
                            col.rgb = lerp(col.rgb, _Accent.rgb, 0.9);
                    }
                    else if (_Mode > 3.5 && _Mode < 4.5)
                    {
                        float streak = 0.5 + 0.5 * sin(IN.uv.x * 46.0 + IN.uv.y * 10.0 + _Phase);
                        col.rgb = lerp(col.rgb, _Edge.rgb, smoothstep(0.62, 0.95, streak) * 0.55);
                    }
                    else if (_Mode > 4.5 && _Mode < 5.5)
                    {
                        float scale = max(_Meniscus * 4.5, 0.001);
                        float2 cell = floor(IN.world.xy / scale);
                        if (Hash(cell + 3.7) > 0.84) col.rgb = lerp(col.rgb, _Accent.rgb, 0.75);
                    }
                    else if (_Mode > 5.5)
                    {
                        float scale = max(_Meniscus * 5.0, 0.001);
                        float2 cell = floor(IN.world.xy / scale);
                        if (Hash(cell + 9.1) > 0.88) col.rgb = lerp(col.rgb, float3(1, 1, 1), 0.4);
                    }

                    if (_Foam > 0.5)
                    {
                        float bubbles = Bubble(IN.world, _B0) + Bubble(IN.world, _B1) + Bubble(IN.world, _B2) + Bubble(IN.world, _B3);
                        col.rgb = lerp(col.rgb, float3(1, 1, 1), saturate(bubbles));
                    }
                }

                float shine = saturate(1.0 - (IN.uv.x - 0.14) / 0.14);
                col.rgb += shine * 0.1;
                float shade = saturate((IN.uv.x - 0.72) / 0.22);
                col.rgb *= lerp(1.0, 0.8, shade);
                col.rgb = saturate(col.rgb);

                float spriteA = tex2D(_MainTex, IN.uv).a;
                col.a = mask * spriteA * IN.color.a;
                return col;
            }
            ENDCG
        }
    }
}
