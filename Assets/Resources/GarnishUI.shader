Shader "LayerLatte/GarnishUI"
{
    // Straws and spoons: the part under the liquid takes the liquid's colour.
    // Dark drinks (espresso) almost hide it, milk lets more of it show through.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Count ("Count", Float) = 0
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
        _Clarity ("Clarity 0-3", Vector) = (0.5,0.5,0.5,0.5)
        _Clarity4 ("Clarity 4", Float) = 0.5
        _Edge ("Surface softness", Float) = 2
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };
            sampler2D _MainTex; float4 _Color;
            float _Count, _S0, _S1, _S2, _S3, _S4, _Clarity4, _Edge;
            float4 _C0, _C1, _C2, _C3, _C4, _Clarity;
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }
            float S(int i) { if (i == 0) return _S0; if (i == 1) return _S1; if (i == 2) return _S2; if (i == 3) return _S3; return _S4; }
            float4 C(int i) { if (i == 0) return _C0; if (i == 1) return _C1; if (i == 2) return _C2; if (i == 3) return _C3; return _C4; }
            float V(int i) { if (i == 0) return _Clarity.x; if (i == 1) return _Clarity.y; if (i == 2) return _Clarity.z; if (i == 3) return _Clarity.w; return _Clarity4; }
            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, IN.uv) * IN.color;
                int n = (int)_Count;
                if (n <= 0) return c;
                float y = IN.world.y;
                int found = -1;
                for (int i = 0; i < 5; i++)
                {
                    if (i >= n) break;
                    if (y <= S(i)) { found = i; break; }
                }
                if (found < 0) return c;
                float top = S(n - 1);
                float under = saturate((top - y) / max(_Edge, 0.0001));
                float3 seen = lerp(C(found).rgb, c.rgb, V(found));
                c.rgb = lerp(c.rgb, seen, under);
                return c;
            }
            ENDCG
        }
    }
}
