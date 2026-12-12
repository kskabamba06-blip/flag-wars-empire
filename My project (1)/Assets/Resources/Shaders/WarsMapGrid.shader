// All land in the map editor, drawn from the grid of cells: flags or colours, province lines, borders and the selection.
Shader "Wars/MapGrid"
{
    Properties
    {
        _Owners ("Owner of each cell", 2D) = "black" {}
        _Regions ("Province of each cell", 2D) = "black" {}
        _Nations ("Looks of each country", 2D) = "black" {}
        _Flags ("Flags", 2DArray) = "" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.5 // low enough for web browsers and phones
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "WarsProjection.cginc"
            #include "WarsEarth.cginc"

            Texture2D<float4> _Owners, _Regions;
            Texture2D<float4> _Nations; // per country: box (middle x, y, width, height) | colour, flag + 1 | brighten | more boxes
            Texture2D<float4> _Places; // per province, 128 in a row: its country, and the column of its box in _Nations
            Texture2DArray<float4> _Flags;
            SamplerState sampler_Flags;
            float _Provinces, _SelectedNation, _SelectedRegion, _Pixel; // _Pixel = one screen pixel, in cells
            #define CELLS int2(4096, 2048)

            struct v2f { float4 pos : SV_POSITION; float2 lonLat : TEXCOORD0; float3 disc : TEXCOORD1; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                float front;
                float3 p = WarsProject(vertex.xy, front);
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.lonLat = vertex.xy;
                o.disc = float3(p.xy / max(_WarsGlobeTurn.z, 1), front);
                return o;
            }

            int Read(Texture2D<float4> t, float2 cell)
            {
                int2 c = int2(floor(cell));
                c.x = (c.x + CELLS.x) & (CELLS.x - 1);
                c.y = clamp(c.y, 0, CELLS.y - 1);
                float2 two = t.Load(int3(c, 0)).rg * 255 + 0.5; // the number's low and high half: every browser and phone can hold these
                return (int)two.r + 256 * (int)two.g;
            }

            // Is anything else within this many cells?
            bool Differs(Texture2D<float4> t, float2 cell, int own, float far)
            {
                return Read(t, cell + float2(far, 0)) != own || Read(t, cell - float2(far, 0)) != own
                    || Read(t, cell + float2(0, far)) != own || Read(t, cell - float2(0, far)) != own;
            }

            float4 Land(float2 cell, float2 lonLat, float2 dx, float2 dy, float border)
            {
                int owner = Read(_Owners, cell);
                if (Differs(_Owners, cell, owner, border)) return float4(0.006, 0.006, 0.008, 1);
                if (owner == 0) return 0;

                float4 box = _Nations.Load(int3(0, owner - 1, 0)), look = _Nations.Load(int3(1, owner - 1, 0));
                // Land far from the rest has its own flag, and each province knows which one is over it.
                int region = Read(_Regions, cell) - 1;
                float2 place = region < 0 ? float2(0, 0) : _Places.Load(int3(region & 127, region >> 7, 0)).rg;
                if ((int)(place.x + 0.5) == owner) box = _Nations.Load(int3((int)(place.y + 0.5), owner - 1, 0));
                else
                {
                    // Land just taken in a war: the nearest box counts.
                    float2 away = max(abs(lonLat - box.xy) - box.zw / 2, 0);
                    float nearest = dot(away, away);
                    for (int k = 3; k < 8 && nearest > 0; k++)
                    {
                        float4 other = _Nations.Load(int3(k, owner - 1, 0));
                        if (other.z <= 0) break;
                        away = max(abs(lonLat - other.xy) - other.zw / 2, 0);
                        float far = dot(away, away);
                        if (far < nearest) { nearest = far; box = other; }
                    }
                }
                float3 c = look.rgb;
                if (look.a > 0.5)
                {
                    // The flag covers the country and is only stretched a little; the parts that stick out are cut off.
                    float shape = clamp(box.z / box.w, 1.35, 2.8), height = max(box.w, box.z / shape);
                    float2 size = float2(height * shape, height);
                    float2 uv = (lonLat - box.xy) / size + 0.5;
                    float4 flag = _Flags.SampleGrad(sampler_Flags, float3(uv, look.a - 1), dx / size, dy / size);
                    c = lerp(c, flag.rgb, flag.a);
                }
                return float4(lerp(c, float3(1, 1, 1), _Nations.Load(int3(2, owner - 1, 0)).x), 1);
            }

            float4 frag (v2f i) : SV_Target
            {
                clip(i.disc.z);
                const float perDegree = CELLS.x / 360.0;
                float2 cell = (i.lonLat + float2(180, 90)) * perDegree;
                float2 dx = ddx(i.lonLat), dy = ddy(i.lonLat);
                float border = max(0.3, 0.85 * _Pixel);

                // Four looks per pixel make smooth lines when zoomed out.
                float4 sum = 0;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float2 s = float2(k & 1, k >> 1) * 0.5 - 0.25;
                    float4 one = Land(cell + (dx * s.x + dy * s.y) * perDegree, i.lonLat, dx, dy, border);
                    sum += float4(one.rgb * one.a, one.a);
                }
                clip(sum.a - 0.01);
                float3 c = sum.rgb / sum.a;

                int owner = Read(_Owners, cell), region = Read(_Regions, cell);
                if (_WarsReal > 0.5)
                {
                    // Hills and valleys from the satellite photo: brighter or darker than the ground around them.
                    float2 world = float2(360, 180), at = i.lonLat / world + 0.5;
                    float3 grey = float3(0.3, 0.59, 0.11);
                    float here = dot(tex2Dgrad(_WarsEarth, at, dx / world, dy / world).rgb, grey);
                    float around = dot(tex2Dlod(_WarsEarth, float4(at, 0, 5)).rgb, grey);
                    c *= clamp(1 + (here / max(around, 0.01) - 1) * 0.45, 0.6, 1.3) * lerp(1, WarsGrain(i.lonLat), 0.5);
                }
                if (_Provinces > 0.001 && owner > 0 && Differs(_Regions, cell, region, max(0.06, 0.5 * _Pixel))) c = lerp(c, 0.01, _Provinces);

                // The selected country or province has a thick gold line inside its edge.
                if (_SelectedNation > 0.5 && owner == (int)(_SelectedNation + 0.5))
                {
                    float wide = max(0.9, 3.2 * _Pixel), slant = wide * 0.7;
                    bool edge = Differs(_Owners, cell, owner, wide)
                        || Read(_Owners, cell + slant) != owner || Read(_Owners, cell - slant) != owner
                        || Read(_Owners, cell + float2(slant, -slant)) != owner || Read(_Owners, cell + float2(-slant, slant)) != owner;
                    if (_SelectedRegion > 0.5) edge = region == (int)(_SelectedRegion + 0.5) && Differs(_Regions, cell, region, wide);
                    if (edge) c = float3(0.85, 0.42, 0.04);
                }
                if (_WarsGlobe > 0.5) c = WarsGlobeLight(c, i.disc.xy, i.disc.z, 0);
                return float4(c, saturate(sum.a / 4));
            }
            ENDCG
        }
    }
}
