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
        Cull Off ZWrite On Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.5 // low enough for web browsers and phones
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #include "UnityCG.cginc"
            #include "WarsProjection.cginc"
            #include "WarsEarth.cginc"
            #include "WarsShadow.cginc"

            Texture2D<float4> _Owners, _Regions;
            Texture2D<float4> _Nations; // per country: box (middle x, y, width, height) | colour, flag + 1 | brighten | more boxes
            Texture2D<float4> _Places; // per province, 128 in a row: its country, and the column of its box in _Nations
            Texture2DArray<float4> _Flags;
            SamplerState sampler_Flags;
            float _Provinces, _SelectedNation, _SelectedRegion, _Pixel; // _Pixel = one screen pixel, in cells
            float4 _Wash; // how strong the flags and colours are over the real ground: x = from far away, y = up close
            #define CELLS int2(4096, 2048)

            float4 _Net; // the net over the flat map: its corner, the size of a step, and 1
            struct v2f { float4 pos : SV_POSITION; float2 lonLat : TEXCOORD0; float4 disc : TEXCOORD1; float3 world : TEXCOORD2; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                float front;
                float2 lonLat = _Net.w > 0.5 ? clamp(_Net.xy + vertex.xy * _Net.z, float2(-180, -90), float2(180, 90)) : vertex.xy;
                float3 p = WarsProject(lonLat, front);
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.lonLat = lonLat;
                o.world = p;
                o.disc = float4(p.xy / max(_WarsGlobeTurn.z, 1), front, _WarsEye.z > 0.5 ? o.pos.w / _WarsEye.x : 1); // w = how much farther away than the middle of the view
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

            // What a country's land looks like here: its colour or its flag. region = the province, as it is written in _Regions.
            float3 Look(int owner, int region, float2 lonLat, float2 dx, float2 dy)
            {
                float4 box = _Nations.Load(int3(0, owner - 1, 0)), look = _Nations.Load(int3(1, owner - 1, 0));
                // Land far from the rest has its own flag, and each province knows which one is over it.
                region--;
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
                return lerp(c, float3(1, 1, 1), _Nations.Load(int3(2, owner - 1, 0)).x);
            }

            // Up close the cells are bigger than pixels, so the borders between them are drawn as smooth curves. Every cell nearby
            // votes for its country, near ones louder. first = who wins here, second = the runner-up, far = cells from the border.
            void Vote(Texture2D<float4> t, float2 cell, out int first, out int second, out float far)
            {
                float2 p = cell - 0.5, base = floor(p), f = p - base;
                float4 wx = float4((1 - f.x) * (1 - f.x) * (1 - f.x), 4 - 6 * f.x * f.x + 3 * f.x * f.x * f.x, 1 + 3 * f.x + 3 * f.x * f.x - 3 * f.x * f.x * f.x, f.x * f.x * f.x) / 6;
                float4 wy = float4((1 - f.y) * (1 - f.y) * (1 - f.y), 4 - 6 * f.y * f.y + 3 * f.y * f.y * f.y, 1 + 3 * f.y + 3 * f.y * f.y - 3 * f.y * f.y * f.y, f.y * f.y * f.y) / 6;
                int who[16];
                float loud[16];
                bool same = true;
                int k;
                [unroll] for (k = 0; k < 16; k++)
                {
                    int x = k & 3, y = k >> 2;
                    who[k] = Read(t, base + float2(x, y) - 0.5);
                    loud[k] = wx[x] * wy[y];
                    if (who[k] != who[0]) same = false;
                }
                first = second = who[5];
                far = 2;
                if (same) return;
                float most = -1, next = 0, sum = 0;
                [unroll] for (int m = 0; m < 4; m++)
                {
                    int one = who[5 + (m & 1) + (m >> 1) * 4]; // the four cells around this pixel
                    if (m > 0 && one == first) continue;
                    float votes = 0;
                    [unroll] for (k = 0; k < 16; k++) if (who[k] == one) votes += loud[k];
                    if (one == 0) votes *= 0.8; // small islands must not drown
                    if (votes > most) { next = most; second = first; most = votes; first = one; }
                    else if (votes > next) { next = votes; second = one; }
                }
                if (next < 0 || second == first)
                {
                    // The other one is farther away than the nearest four cells.
                    next = 0;
                    [unroll] for (k = 0; k < 16; k++) if (who[k] != first) { next += loud[k]; second = who[k]; }
                }
                far = (most - next) / max(most + next, 0.001) * 0.75;
            }

            float4 Land(float2 cell, float2 lonLat, float2 dx, float2 dy, float border)
            {
                int owner = Read(_Owners, cell);
                if (Differs(_Owners, cell, owner, border)) return float4(0.006, 0.006, 0.008, 1);
                if (owner == 0) return 0;
                return float4(Look(owner, Read(_Regions, cell), lonLat, dx, dy), 1);
            }

            float4 frag (v2f i) : SV_Target
            {
                clip(i.disc.z);
                float onePixel = _Pixel * i.disc.w;
                const float perDegree = CELLS.x / 360.0;
                float2 cell = (i.lonLat + float2(180, 90)) * perDegree;
                float2 dx = ddx(i.lonLat), dy = ddy(i.lonLat);
                float degrees = max(abs(dx.x) + abs(dy.x), abs(dx.y) + abs(dy.y)); // in one pixel
                bool close = onePixel < 0.62;

                int owner, region = Read(_Regions, cell), other;
                float4 sum = 0;
                float ink = 0, edge = 2; // ink = how black the border is here, edge = cells to the border
                if (close)
                {
                    // A little wobble makes straight rows of cells look like rivers and hills made them.
                    float2 wobble = float2(WarsNoise(cell * 0.9) + WarsNoise(cell * 2.1 + 5) * 0.5, WarsNoise(cell * 0.9 + 31) + WarsNoise(cell * 2.1 + 17) * 0.5) - 0.75;
                    float2 at = cell + wobble * 0.42 * saturate((0.62 - onePixel) * 4);
                    Vote(_Owners, at, owner, other, edge);
                    float half_ = onePixel * (owner > 0 && other > 0 ? 1.15 : 0.8);
                    ink = saturate((half_ - edge) / onePixel + 0.5);
                    int land = owner > 0 ? owner : other;
                    float cover = land == 0 ? 0 : saturate((owner > 0 ? edge : -edge) / onePixel + 0.5);
                    if (owner == 0 || other == 0) ink *= 0.75; // the coast has a softer line
                    sum = float4(land > 0 ? Look(land, region, i.lonLat, dx, dy) : float3(0, 0, 0), max(cover, land > 0 ? ink : 0));
                    clip(sum.a - 0.01);
                }
                else
                {
                    // Four looks per pixel make smooth lines when zoomed out.
                    owner = Read(_Owners, cell);
                    float border = max(0.3, 0.8 * onePixel);
                    [unroll] for (int k = 0; k < 4; k++)
                    {
                        float2 s = float2(k & 1, k >> 1) * 0.5 - 0.25;
                        float4 one = Land(cell + (dx * s.x + dy * s.y) * perDegree, i.lonLat, dx, dy, border);
                        sum += float4(one.rgb * one.a, one.a);
                    }
                    clip(sum.a - 0.01);
                    sum = float4(sum.rgb / sum.a, sum.a / 4);
                }

                float3 c = sum.rgb;
                float lights = 0, lake = 0;
                if (_WarsReal > 0.5)
                {
                    float2 world = float2(360, 180), at = WarsEarthUv(i.lonLat);
                    float3 grey = float3(0.3, 0.59, 0.11);
                    float3 earth = tex2Dgrad(_WarsEarth, at, dx / world, dy / world).rgb;
                    float3 info = tex2Dgrad(_WarsInfo, at, dx / world, dy / world).rgb;
                    float grain = WarsGrainFor(i.lonLat, degrees);
                    lights = info.b;
                    // Forests, deserts and fields make the colours a little brighter or darker, and the mountains have sun and shadow.
                    float here = dot(earth, grey), around = dot(tex2Dlod(_WarsEarth, float4(at, 0, _WarsBlurry)).rgb, grey);
                    float ground = clamp(1 + (here / max(around, 0.01) - 1) * 0.4, 0.6, 1.3) * lerp(1, grain, 0.6);
                    float hills = clamp(info.g * 2, 0.25, 1.8);
                    earth = pow(max(earth, 0), 0.82) * 1.15 * grain;
                    // Close to the ground the real land shows through. Beside the borders the colour stays strong.
                    float wash = lerp(_Wash.x, _Wash.y, saturate((0.12 - degrees) / 0.09));
                    if (close) wash = lerp(wash, max(wash, 0.8), saturate(1 - edge / 0.62));
                    c = lerp(earth, c * ground, wash) * lerp(1, hills, 0.85);
                    float snow = WarsSnowAt(i.lonLat, info.r) * (0.72 + 0.5 * saturate(here * 6) * grain); // dark forests stand out of the snow
                    // Thick snow on the mountains, and thin snow in patches on flat land, so every flag stays easy to see.
                    float nearby = saturate((0.12 - degrees) / 0.09);
                    float patches = smoothstep(0.35, 0.75, WarsNoise(i.lonLat * 1.7) * 0.5 + WarsNoise(i.lonLat * 5.3 + 11) * 0.3 + WarsNoise(i.lonLat * 17) * 0.2);
                    float steep = saturate(abs(info.g - 0.5) * 3.2), high = saturate(info.r * 5 - 0.35);
                    float thick = saturate(0.05 + 0.13 * patches + 0.6 * max(high, steep * 0.8)) * lerp(0.8, 1, nearby);
                    c = lerp(c, float3(0.78, 0.83, 0.9) * lerp(1, hills, 0.75) * lerp(1, grain, 0.5), snow * thick);
                    // Real lakes, with a soft dark shore. In winter the northern ones freeze.
                    float wet = tex2Dgrad(_WarsLakes, at, dx / world, dy / world).r, soft = clamp(degrees * 9, 0.06, 0.5);
                    lake = smoothstep(0.5 - soft, 0.5 + soft, wet);
                    c *= 1 - 0.45 * saturate(1 - abs(wet - 0.45) / (soft + 0.12)) * saturate((0.12 - degrees) / 0.06);
                    float3 water = float3(0.009, 0.052, 0.18) * (0.85 + 0.3 * WarsNoise(i.lonLat * 6 + _Time.y * 0.2));
                    c = lerp(c, lerp(water, float3(0.55, 0.64, 0.74), snow * 0.75), lake);
                }
                if (_Provinces > 0.001 && owner > 0)
                {
                    float thin = 0;
                    if (close)
                    {
                        int mine, theirs;
                        float far;
                        Vote(_Regions, cell, mine, theirs, far);
                        thin = mine > 0 && theirs > 0 ? saturate((0.5 * onePixel - far) / onePixel + 0.5) : 0;
                    }
                    else thin = Differs(_Regions, cell, region, max(0.06, 0.5 * onePixel)) ? 1 : 0;
                    c = lerp(c, 0.01, _Provinces * thin * (1 - lake));
                }
                c = lerp(c, float3(0.004, 0.004, 0.006), ink * 0.92);

                // The selected country or province has a thick gold line inside its edge.
                if (_SelectedNation > 0.5 && owner == (int)(_SelectedNation + 0.5))
                {
                    float wide = max(0.25, 3.2 * onePixel), slant = wide * 0.7, gold = 0;
                    if (_SelectedRegion > 0.5) gold = region == (int)(_SelectedRegion + 0.5) && Differs(_Regions, cell, region, max(wide, 0.5)) ? 1 : 0;
                    else if (close && 3.4 * onePixel < 0.5) gold = saturate((3.4 * onePixel - edge) / onePixel + 0.5);
                    else gold = Differs(_Owners, cell, owner, wide)
                        || Read(_Owners, cell + slant) != owner || Read(_Owners, cell - slant) != owner
                        || Read(_Owners, cell + float2(slant, -slant)) != owner || Read(_Owners, cell + float2(-slant, slant)) != owner ? 1 : 0;
                    c = lerp(c, float3(0.85, 0.42, 0.04), gold);
                }
                c *= 0.5 + 0.5 * WarsSun(i.world);
                if (_WarsGlobe > 0.5) c = WarsGlobeLight(c, i.disc.xy, i.disc.z, 0, lights, WarsClouds(i.lonLat, i.disc.z));
                else if (_WarsNight > 0.001) c = WarsDark(c, lights, _WarsNight);
                return float4(c, saturate(sum.a));
            }
            ENDCG
        }
    }
}
