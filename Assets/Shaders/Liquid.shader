Shader "LayerLatte/LiquidUI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _MaskTex ("Mask", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Count ("Count", Float) = 0
        _Top ("Top", Float) = 0
        _Foam ("Surface Foam", Float) = 0
        _WaveLayers ("Visible Layer Boundaries", Vector) = (0,0,0,0)
        _ChocolateLayers ("Chocolate Flags (Layers 0-3)", Vector) = (0,0,0,0)
        _FoamLayers ("Foam Flags (Layers 0-3)", Vector) = (0,0,0,0)
        _LiquidBottom ("Liquid Bottom", Float) = 0
        _Mode ("Mode", Float) = 0
        _Wobble ("Wobble", Float) = 0
        _Freq ("Freq", Float) = 0.03
        _WaveOriginX ("Wave Origin", Float) = 0
        _TopWaveFreq ("Surface Wave Frequency", Float) = 0.04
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
            float4 _FoamLayers;
            float4 _WaveLayers, _ChocolateLayers;
            float _WaveOriginX, _TopWaveFreq;
            float _LiquidBottom;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float LayerHeight(int index)
            {
                if (index == 0) return _S0;
                if (index == 1) return _S1;
                if (index == 2) return _S2;
                if (index == 3) return _S3;
                return _S4;
            }

            float4 LayerColor(int idx)
            {
                if (idx == 1) return _C1;
                if (idx == 2) return _C2;
                if (idx == 3) return _C3;
                if (idx == 4) return _C4;
                return _C0;
            }

            float LayerFoam(int index)
            {
                if (index == (int)_Top) return _Foam;
                if (index == 0) return _FoamLayers.x;
                if (index == 1) return _FoamLayers.y;
                if (index == 2) return _FoamLayers.z;
                return _FoamLayers.w;
            }

            float LayerY(int index, float worldX)
            {
                float y = LayerHeight(index);
                bool onTop = index == (int)_Top;
                if (!onTop && _WaveLayers[min(index, 3)] < 0.5) return y;

                float foam = LayerFoam(index);
                if (!onTop) foam = max(foam, LayerFoam(index + 1));
                float bottom = index == 0 ? _LiquidBottom : LayerHeight(index - 1);
                // Keep moving boundaries ordered while layers grow or shrink during a pour.
                float amplitude = min(_Fluff * lerp(0.60, 1.0, foam), max(0.0, y - bottom) * 0.24);
                if (!onTop)
                    amplitude = min(amplitude, max(0.0, LayerHeight(index + 1) - y) * 0.24);
                float frequency = onTop ? _TopWaveFreq : _Freq * 1.65;
                float phase = (worldX - _WaveOriginX) * frequency + _Phase * 0.43 + index * 0.94;
                float ripple = sin(phase) * 0.88 + sin(phase * 1.7 + 0.60) * 0.12;
                // Foam gets a quicker, bumpier secondary ripple so the crest feels alive.
                ripple += foam * (sin(phase * 3.3 + _Phase * 0.9) * 0.16 + sin(phase * 5.1 - _Phase * 1.3) * 0.07);
                return y + ripple * amplitude;
            }

            float Hash(float2 cell)
            {
                return frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
            }

            // One grid of foam bubbles: x = dark rim, y = disk, z = glint.
            float3 FoamBubble(float worldX, float y, float bottom, int layer, float cellUnits, float salt, float rise)
            {
                float unit = max(_Meniscus, 0.0001);
                float size = unit * cellUnits;
                float2 grid = float2((worldX - _WaveOriginX) / size + salt * 0.37, (y - bottom) / size - _Phase * rise);
                float2 cell = floor(grid) + float2(layer * 11.0 + salt, layer * 7.0 + salt * 3.0);
                float seed = Hash(cell);
                float cycle = frac(_Phase * 0.15 + Hash(cell + 17.0));
                float2 center = 0.5 + float2(Hash(cell + 2.0) - 0.5, Hash(cell + 4.0) - 0.5) * 0.36;
                center.x += sin(_Phase * 0.8 + seed * 6.28) * 0.05;
                float2 local = frac(grid) - center;
                float radius = lerp(0.12, 0.40, Hash(cell + 6.0)) * lerp(0.8, 1.0, cycle);
                float d = length(local);
                float aa = 0.35 / cellUnits;
                float disk = 1.0 - smoothstep(radius - aa, radius + aa, d);
                float inner = 1.0 - smoothstep(radius * 0.55, radius * 0.85, d);
                float glint = 1.0 - smoothstep(radius * 0.12, radius * 0.3, length(local - radius * float2(-0.35, 0.38)));
                float life = smoothstep(0.0, 0.14, cycle) * (1.0 - smoothstep(0.8, 1.0, cycle));
                float strength = life * step(0.22, seed);
                return float3(saturate(disk - inner), disk, glint * disk) * strength;
            }

            float3 ShadeFoam(float3 color, float worldX, float y, float bottom, float top, int layer)
            {
                float unit = max(_Meniscus, 0.0001);
                float edgeFade = smoothstep(0.0, unit * 1.5, min(y - bottom, top - y));
                // Three sizes of bubbles, each drifting up at its own pace.
                float3 big = FoamBubble(worldX, y, bottom, layer, 7.5, 0.0, 0.09);
                float3 mid = FoamBubble(worldX, y, bottom, layer, 4.0, 5.0, 0.14);
                float3 tiny = FoamBubble(worldX, y, bottom, layer, 2.3, 9.0, 0.2) * 0.75;
                float rim = max(big.x, max(mid.x, tiny.x));
                float disk = max(big.y, max(mid.y, tiny.y));
                float glint = max(big.z, max(mid.z, tiny.z));
                color = lerp(color, color * float3(0.70, 0.71, 0.74), (0.75 * rim + 0.12 * disk) * edgeFade);
                return lerp(color, float3(0.99, 0.99, 1.0), glint * 0.7 * edgeFade);
            }

            // One lane of crest bubbles in the liquid's own colour: x = coverage, y = rim, z = glint.
            float3 CrestBubble(float worldX, float height, int layer, float laneUnits, float salt, float minSize, float maxSize, float jitter, float drift)
            {
                float unit = max(_Meniscus, 0.0001);
                float above = height / unit;
                float lane = (worldX - _WaveOriginX) / (unit * laneUnits) + _Phase * drift + salt * 0.31;
                float2 cell = float2(floor(lane), layer + 23.0 + salt);
                float seed = Hash(cell);
                float age = frac(_Phase * lerp(0.13, 0.24, seed) + seed);
                float x = (frac(lane) - 0.5) * laneUnits + (Hash(cell + 9.0) - 0.5) * jitter;
                float size = lerp(minSize, maxSize, Hash(cell + 15.0));
                float r = size * lerp(0.25, 1.0, smoothstep(0.06, 0.59, age));
                float2 p = float2(x, above * 1.08 + size * 0.15);
                float d = length(p);
                float alive = smoothstep(0.03, 0.16, age) * (1.0 - smoothstep(0.66, 0.75, age)) * step(0.18, seed);
                float dome = (1.0 - smoothstep(r - 0.3, r + 0.3, d)) * alive;
                float rim = dome * smoothstep(r * 0.6, r * 0.95, d);
                float glint = dome * (1.0 - smoothstep(r * 0.12, r * 0.3, length(p - r * float2(-0.35, 0.4))));
                float pop = smoothstep(0.69, 0.76, age) * (1.0 - smoothstep(0.81, 0.98, age));
                float lifted = length(float2(x, above - size * lerp(0.1, 0.95, age)));
                pop *= (1.0 - smoothstep(0.08, 0.3, abs(lifted - r * 0.78))) * smoothstep(0.1, 1.0, above) * step(0.18, seed);
                return float3(max(dome, pop * 0.7), max(rim, pop), glint);
            }

            float3 SurfaceBubbles(float worldX, float height, int layer)
            {
                float unit = max(_Meniscus, 0.0001);
                float above = height / unit;
                if (above < 0.0 || above > 8.0) return 0.0;
                float3 big = CrestBubble(worldX, height, layer, 9.0, 0.0, 1.3, 3.1, 1.6, 0.05);
                float3 small = CrestBubble(worldX, height, layer, 4.6, 31.0, 0.5, 1.3, 1.0, -0.08);
                return max(big, small);
            }

            float3 CrestColor(float3 baseColor, float3 bubbles)
            {
                float3 dome = lerp(baseColor, saturate(baseColor + 0.42), 0.45);
                dome = lerp(dome, dome * float3(0.78, 0.79, 0.82), bubbles.y * 0.8);
                return lerp(dome, float3(1.0, 1.0, 1.0), bubbles.z * 0.75);
            }

            // Big chocolate chips: x = chip, y = highlight.
            float2 ChocolateChips(float worldX, float y, float middle, int layer)
            {
                float scale = max(_Meniscus * 10.0, 0.001);
                float2 grid = float2((worldX - _WaveOriginX) / scale, (y - middle) / scale + 0.5);
                float2 cell = floor(grid) + float2(layer * 13.0, 11.0);
                float seed = Hash(cell);
                float2 center = float2(0.3 + Hash(cell + 7.0) * 0.4, 0.3 + Hash(cell + 3.0) * 0.4);
                center.y += sin(_Phase * 0.35 + seed * 6.28) * 0.03;
                float r = lerp(0.17, 0.28, Hash(cell + 17.0));
                float2 local = frac(grid) - center;
                float ang = atan2(local.y, local.x);
                float rr = r * (1.0 + 0.12 * sin(ang * 3.0 + seed * 20.0) + 0.06 * sin(ang * 5.0 + seed * 7.0));
                float d = length(local);
                float chip = (1.0 - smoothstep(rr - 0.04, rr + 0.04, d)) * step(0.3, seed);
                float hi = chip * (1.0 - smoothstep(r * 0.12, r * 0.32, length(local - r * float2(-0.35, 0.4))));
                return float2(chip, hi);
            }

            // Round dots on a jittered grid: x = dot, y = small glint. Slow drift keeps them alive.
            float2 Dots(float worldX, float y, float cellUnits, float rMin, float rMax, float density, float salt, float drift)
            {
                float scale = max(_Meniscus * cellUnits, 0.001);
                float2 grid = float2((worldX - _WaveOriginX) / scale + salt, y / scale - _Phase * drift);
                float2 cell = floor(grid);
                float seed = Hash(cell + salt);
                float2 center = float2(0.3 + Hash(cell + 7.0 + salt) * 0.4, 0.3 + Hash(cell + 3.0 + salt) * 0.4);
                float r = lerp(rMin, rMax, Hash(cell + 17.0 + salt));
                float2 local = frac(grid) - center;
                float d = length(local);
                float aa = 0.6 / cellUnits;
                float dotA = step(1.0 - density, seed) * (1.0 - smoothstep(r - aa, r + aa, d));
                float glint = dotA * (1.0 - smoothstep(r * 0.15, r * 0.4, length(local - r * float2(-0.35, 0.4))));
                return float2(dotA, glint);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                if (_Count < 0.5) discard;
                float mask = tex2D(_MaskTex, IN.uv).a * tex2D(_MainTex, IN.uv).a;
                if (mask < 0.05) discard;

                float y = IN.world.y + sin(IN.world.x * _Freq + _Phase) * _Wobble;
                int found = -1;
                float surf = 0;
                float prev = _LiquidBottom;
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
                if (found < 0)
                {
                    if (_Foam < 0.5) discard;
                    float crest = LayerY((int)_Top, IN.world.x);
                    float3 bubbles = SurfaceBubbles(IN.world.x, y - crest, (int)_Top);
                    float3 dome = CrestColor(LayerColor((int)_Top).rgb, bubbles);
                    return float4(dome, bubbles.x * mask * IN.color.a);
                }

                float4 col = LayerColor(found);
                float edge = max(_Seam, 0.0001);
                if (found > 0 && y - prev < edge)
                    col.rgb = lerp(LayerColor(found - 1).rgb, col.rgb, smoothstep(-edge, edge, y - prev));
                else if (found < (int)_Top && surf - y < edge)
                    col.rgb = lerp(col.rgb, LayerColor(found + 1).rgb, smoothstep(-edge, edge, y - surf));

                if (LayerFoam(found) > 0.5)
                    col.rgb = ShadeFoam(col.rgb, IN.world.x, y, prev, surf, found);
                else if (found > 0 && LayerFoam(found - 1) > 0.5)
                {
                    float3 bubbles = SurfaceBubbles(IN.world.x, y - prev, found - 1);
                    float3 dome = CrestColor(LayerColor(found - 1).rgb, bubbles);
                    col.rgb = lerp(col.rgb, dome, bubbles.x * 0.9);
                }

                bool onTop = found == (int)_Top;
                bool chocolate = onTop ? _Mode > 2.5 && _Mode < 3.5 : _ChocolateLayers[min(found, 3)] > 0.5;
                if (chocolate)
                {
                    float2 chip = ChocolateChips(IN.world.x, y, (prev + surf) * 0.5, found);
                    col.rgb = lerp(col.rgb, col.rgb * float3(0.48, 0.40, 0.34), chip.x * 0.95);
                    col.rgb = lerp(col.rgb, saturate(col.rgb + 0.22), chip.y * 0.6);
                }

                if (onTop)
                {
                    float lip = saturate(1.0 - (surf - y) / max(_Meniscus, 0.0001));
                    col.rgb = lerp(col.rgb, saturate(col.rgb + 0.42), lip * 0.9);
                    if (_Mode < 0.5)
                    {
                        float crema = saturate(1.0 - (surf - y) / max(_Meniscus * 5.5, 0.0001));
                        col.rgb = lerp(col.rgb, _Accent.rgb, crema * 0.72);
                    }
                    else if (_Mode > 3.5 && _Mode < 4.5)
                    {
                        float streak = 0.5 + 0.5 * sin(IN.uv.x * 46.0 + IN.uv.y * 10.0 + _Phase);
                        col.rgb = lerp(col.rgb, _Edge.rgb, smoothstep(0.62, 0.95, streak) * 0.55);
                    }
                    else if (_Mode > 4.5 && _Mode < 5.5)
                    {
                        // Matcha: soft powder - fine darker and lighter grains.
                        float2 dark = Dots(IN.world.x, y, 3.2, 0.14, 0.26, 0.45, 3.7, 0.04);
                        float2 light = Dots(IN.world.x, y, 2.6, 0.12, 0.22, 0.55, 8.3, 0.06);
                        col.rgb = lerp(col.rgb, _Accent.rgb, dark.x * 0.35);
                        col.rgb = lerp(col.rgb, saturate(col.rgb + 0.25), light.x * 0.3);
                    }
                    else if (_Mode > 5.5)
                    {
                        // Berry: little round berries with a glint.
                        float2 berry = Dots(IN.world.x, y, 7.0, 0.16, 0.27, 0.5, 9.1, 0.03);
                        col.rgb = lerp(col.rgb, _Accent.rgb, berry.x * 0.9);
                        col.rgb = lerp(col.rgb, float3(1, 0.9, 0.93), berry.y * 0.7);
                    }
                }

                float shine = saturate(1.0 - (IN.uv.x - 0.14) / 0.14);
                col.rgb += shine * 0.1;
                float shade = saturate((IN.uv.x - 0.72) / 0.22);
                col.rgb *= lerp(1.0, 0.8, shade);
                // Depth: the liquid gets a touch deeper toward the bottom of the vessel.
                float depth = saturate((y - _LiquidBottom) / max(_Meniscus * 30.0, 0.0001));
                col.rgb *= lerp(0.86, 1.0, depth);
                // Slightly richer colour so layers read clearly through the glass.
                float luma = dot(col.rgb, float3(0.3, 0.59, 0.11));
                col.rgb = lerp(float3(luma, luma, luma), col.rgb, 1.12);
                col.rgb = saturate(col.rgb);

                col.a = mask * IN.color.a;
                return col;
            }
            ENDCG
        }
    }
}
