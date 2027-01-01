#ifndef WSPACE_SOLAR_WORLDS_INCLUDED
#define WSPACE_SOLAR_WORLDS_INCLUDED

// Local surface frame in metres. Positive Y is up. The host supplies
// float3 SolarSkyReflection(float3 worldDirection) in scene-linear radiance.
// No imported textures, resource bindings, camera constants or Unity dependencies.

// Four adjacent corners in x-major order. Hash integer lattice coordinates so
// the CPU collision proxy and the GPU see the same canyon, including at x < 0.
float4 WsLattice(float2 p)
{
    uint2 cell = asuint((int2)floor(p));
    uint base = cell.x * 0x9e3779b1u + cell.y * 0x85ebca77u + 0x6ca59a3bu;
    uint4 h = base + uint4(0u, 0x9e3779b1u, 0x85ebca77u, 0x24234428u);
    h = (h ^ (h >> 16)) * 0x7feb352du;
    h = (h ^ (h >> 15)) * 0x846ca68bu;
    return float4(h >> 9) * (1.0 / 4194304.0) - 1.0;
}

float WsNoise(float2 p)
{
    float4 h = WsLattice(p);
    float2 f = frac(p);
    f *= f * (3.0 - 2.0 * f);
    float2 two = lerp(h.xz, h.yw, f.x);
    return lerp(two.x, two.y, f.y);
}

// BEGIN SHARED GEOMETRY
// Orthogonal rotation between successive geological scales suppresses grid axes.
float2 WsTurn(float2 p)
{
    return float2(0.8f * p.x + 0.6f * p.y, 0.8f * p.y - 0.6f * p.x);
}

float WsValley(float2 p)
{
    float z = p.y;
    float bends = 24.0f * sin(0.00274f * z) - 18.0f * sin(0.00113f * z);
    float divide = smoothstep(2450.0f, 6750.0f, abs(z));
    bends += divide * (1140.0f * sin(0.00032f * z) - 820.0f * sin(0.00089f * z));
    return p.x - bends;
}

float WsBand(float spacing, float wavelength)
{
    return 1.0f - smoothstep(0.17f * wavelength, 0.71f * wavelength, spacing);
}

float WsIceberg(float2 p, float size)
{
    float2 q = WsTurn(p) * float2(1.22f, 0.69f);
    float edge = size - max(abs(q.x), max(abs(q.y), abs(q.x + q.y) * 0.69f));
    return edge;
}

// Ground before the water plane. A drowned U-valley with asymmetric spurs,
// exposed bedrock, cirque headwalls, crushed ice and three detached seracs.
float WsFjord(float2 p, float spacing)
{
    float bank = abs(WsValley(p));
    float2 q = WsTurn(p);
    float fault = WsNoise(q * 0.00127f + float2(2.7f, -0.37f));
    float toe = WsNoise(p * 0.0048f + float2(11.4f, -3.3f));
    float coast = bank - 326.0f + 104.0f * fault + 65.0f * toe;
    float2 u = WsTurn(q) + float2(156.0f * fault + 22.0f * toe, 80.0f * fault - 32.0f * toe);
    float arc = WsNoise(u * 0.00059f + float2(1.6f, -2.6f));
    float ridge = abs(WsNoise(u * 0.00122f + float2(-1.4f, 3.6f)));
    float spur = abs(WsNoise(WsTurn(u) * 0.00249f));
    float rill = abs(WsNoise(WsTurn(WsTurn(u)) * 0.0052f));
    float mass = 1560.0f + 470.0f * arc - 1080.0f * ridge - 565.0f * spur - 240.0f * rill;
    mass = max(150.0f, mass + 175.0f * fault);
    float rise = 1.0f - exp2(-0.00185f * max(0.0f, coast + 42.0f));
    float wall = rise * mass + smoothstep(-4.0f, 125.0f, coast) * (110.0f + 75.0f * toe);
    float fine = WsNoise(q * 0.013f) * 53.0f * WsBand(spacing, 78.0f);
    fine += WsNoise(u * 0.032f) * 18.0f * WsBand(spacing, 31.0f);
    fine += WsNoise(p * 0.081f) * 6.4f * WsBand(spacing, 12.0f);
    fine += WsNoise(q * 0.213f) * 1.6f * WsBand(spacing, 4.7f);
    wall += fine * (0.26f + 0.74f * smoothstep(0.0f, 300.0f, coast));
    // Erosion cuts across the main ridge. Joints become narrow, deep and
    // nearly parallel on the mid-slope. Back walls keep their massive forms.
    [branch] if (spacing < 60.0f)
    {
        float2 gully = p * float2(0.0039f, 0.0123f) + float2(fault, 0.71f * toe + 0.33f * rill);
        float rib = WsNoise(gully);
        float chisel = WsNoise(gully * 2.77f + float2(0.31f * rib, 0.23f * toe));
        float gullies = (0.44f - abs(rib)) * 156.0f * WsBand(spacing, 84.0f);
        gullies += (0.41f - abs(chisel)) * 66.0f * WsBand(spacing, 32.0f);
        wall += gullies * smoothstep(0.0f, 470.0f, coast);
    }
    float bed = wall - 53.0f + 16.0f * fault + 8.0f * toe;
    float block = WsIceberg(p - float2(198.0f, -990.0f), 46.0f);
    block = max(block, WsIceberg(p - float2(-208.0f, 710.0f), 61.0f));
    block = max(block, WsIceberg(p - float2(253.0f, 2170.0f), 94.0f));
    float shattered = block + 0.32f * fine;
    float ice = min(shattered * 3.1f, 0.56f * shattered + 21.0f + 0.22f * fine);
    return max(bed, ice);
}

// Windward scarp on a resistant cap above a talus apron. Interleaving the
// retreat of neighbouring escarpments leaves isolated mesas on the floor.
float WsButte(float2 p, float radius, float height, float notch)
{
    float d = radius - length(p * float2(1.11f, 0.84f)) + notch;
    float cap = smoothstep(-6.0f, 28.0f, d);
    return height * (0.23f * smoothstep(-125.0f, 0.0f, d) + 0.77f * cap);
}

float WsChasma(float2 p, float spacing)
{
    float bank = abs(WsValley(p));
    float2 q = WsTurn(p);
    float fore = WsNoise(q * 0.0017f + float2(13.4f, -3.1f));
    float wash = WsNoise(p * float2(0.0018f, 0.0034f) + float2(0.66f, 2.3f));
    float joint = WsNoise(WsTurn(q) * 0.0062f);
    float scree = WsNoise(q * 0.0158f) * WsBand(spacing, 64.0f);
    float ribs = WsNoise(p * 0.044f) * WsBand(spacing, 23.0f);
    float chip = WsNoise(WsTurn(q) * 0.138f) * WsBand(spacing, 7.3f);
    float scallop = 46.0f * joint + 19.0f * scree + 6.4f * ribs + 1.9f * chip;
    float undercut = smoothstep(93.0f, 270.0f, bank);
    float d = bank - 160.0f + undercut * (154.0f * wash + 96.0f * fore + scallop);
    float foundation = 137.0f * smoothstep(-50.0f, 245.0f, d);
    float bed = WsNoise(WsTurn(q) * 0.00082f + float2(5.7f, -2.4f));
    float scarp = (256.0f + 123.0f * fore) * smoothstep(64.0f, 117.0f, d);
    scarp += (382.0f - 156.0f * bed) * smoothstep(202.0f, 313.0f, d + 158.0f * joint);
    scarp += 520.0f * smoothstep(415.0f, 650.0f, d - 300.0f * wash + 210.0f * fore);
    scarp += smoothstep(130.0f, 1350.0f, d) * (360.0f * bed + 135.0f * fore + 29.0f * joint);
    float mesa = WsButte(p - float2(-280.0f, -720.0f), 89.0f, 317.0f, 0.55f * scallop);
    mesa = max(mesa, WsButte(p - float2(315.0f, 1240.0f), 133.0f, 473.0f, 0.61f * scallop));
    float rock = max(foundation + undercut * scarp, mesa * undercut);
    float2 flutes = float2(q.x * 0.011f, q.y * 0.018f) + float2(fore * 0.46f, wash * 0.59f);
    float hoodoo = WsNoise(flutes);
    float flake = WsNoise(flutes * 3.2f + float2(0.43f * hoodoo, 0.56f * scree));
    float ledges = 3.1f * sin(rock * 0.181f) + 0.85f * sin(rock * 0.47f);
    float promontory = smoothstep(0.23f, 0.75f, wash + 0.27f * joint + 0.15f * hoodoo);
    rock += smoothstep(184.0f, 410.0f, rock) * promontory * (110.0f + 131.0f * fore);
    float incision = (0.22f - abs(hoodoo)) * 44.0f * WsBand(spacing, 57.0f);
    incision += (0.28f - abs(flake)) * 12.0f * WsBand(spacing, 17.0f);
    rock += smoothstep(36.0f, 112.0f, rock) * incision;
    float debris = 8.0f * scree + 3.3f * ribs + 0.97f * chip + 11.4f * joint;
    rock += smoothstep(0.0f, 100.0f, rock) * (debris + ledges * WsBand(spacing, 16.0f));
    float dunes = WsNoise(float2(q.x * 0.034f, q.y * 0.007f) + float2(0.62f * joint, 0.7f * wash));
    float floorY = 10.0f + 4.0f * fore + 2.7f * joint + 1.55f * dunes * WsBand(spacing, 34.0f);
    float gravel = smoothstep(0.23f, 0.66f, scree + 0.46f * ribs + 0.19f * chip);
    float fans = gravel * smoothstep(32.0f, 163.0f, bank) * (5.3f + 2.4f * chip);
    return max(0.0f, floorY + rock + fans);
}

// Shield flanks and collapsed calderas. Vents and surface emissive rings use
// the same distance field so the glow follows the broken lip of the crater.
float WsVentRadius(float2 p, float ragged)
{
    float a = length(p - float2(-875.0f, -880.0f)) * (1.0f / 880.0f);
    float b = length(p - float2(960.0f, 1520.0f)) * (1.0f / 970.0f);
    float c = length(p - float2(70.0f, 5300.0f)) * (1.0f / 2280.0f);
    return min(a, min(b, c)) + ragged;
}

float WsBasalt(float2 p, float spacing)
{
    float bank = abs(WsValley(p));
    float2 q = WsTurn(p);
    float lith = WsNoise(q * 0.0013f + float2(-4.7f, 8.3f));
    float crack = WsNoise(WsTurn(q) * 0.0036f);
    float reef = WsNoise(p * 0.0083f + float2(0.95f, -0.2f));
    float blocks = WsNoise(q * 0.024f) * WsBand(spacing, 42.0f);
    float clast = WsNoise(p * 0.067f) * WsBand(spacing, 15.0f);
    float rock = WsNoise(WsTurn(q) * 0.185f) * WsBand(spacing, 5.4f);
    float r = WsVentRadius(p, 0.068f * crack + 0.029f * reef + 0.009f * blocks);
    float cone = saturate(1.0f - r);
    float caldera = smoothstep(0.117f, 0.197f, r);
    cone = cone * cone * (0.22f + 0.78f * caldera);
    float island = 0.38f * lith + 0.47f * crack + 0.26f * reef;
    float bankDist = bank - 183.0f + 52.0f * reef + 134.0f * crack + 22.0f * blocks;
    float rise = smoothstep(75.0f, 225.0f, bank);
    float crag = (275.0f + 142.0f * lith) * smoothstep(-10.0f, 355.0f, bankDist);
    crag += 520.0f * smoothstep(242.0f, 1760.0f, bankDist) * (1.0f + island);
    crag += 193.0f * smoothstep(0.17f, 0.59f, island) * smoothstep(90.0f, 380.0f, bankDist);
    float columns = WsNoise(q * 0.0021f + float2(0.38f * crack, 0.25f * reef));
    crag += smoothstep(0.21f, 0.43f, columns) * smoothstep(89.0f, 508.0f, bankDist) * 187.0f;
    float summit = lerp(915.0f, 2320.0f, smoothstep(3010.0f, 3640.0f, p.y));
    float flanks = max(crag * (1.0f - 0.66f * cone), cone * summit);
    // Broad columnar buttresses alternate with radial gullies around each
    // vent. Varying bank widths expose shelves of broken cooled lava.
    float2 scar = p * float2(0.0057f, 0.011f) + float2(0.76f * reef, 0.44f * crack);
    float spall = WsNoise(scar);
    float outcrop = WsNoise(WsTurn(scar) * 2.65f + float2(0.34f * spall, 0.21f * blocks));
    float weather = (0.34f - abs(spall)) * 157.0f * WsBand(spacing, 95.0f);
    weather += (0.35f - abs(outcrop)) * 55.0f * WsBand(spacing, 34.0f);
    float stratification = sin(flanks * 0.071f + 0.75f * spall) * 8.6f * WsBand(spacing, 46.0f);
    flanks += smoothstep(14.0f, 142.0f, flanks) * (weather + stratification);
    float detail = 29.0f * blocks + 9.6f * clast + 3.1f * rock;
    float rift = WsNoise(float2(p.x * 0.015f + 1.3f * reef, p.y * 0.0045f));
    float lava = -4.1f + 10.9f * rift + 3.6f * blocks + 1.46f * clast + 0.63f * rock;
    return max(0.0f, lava + rise * (flanks + 29.0f * island + detail));
}

float WorldHeightLOD(float2 xz, int planet, float spacing)
{
    float h = 0.0f;
    [branch] if (planet == 0) h = max(0.0f, WsFjord(xz, spacing));
    else if (planet == 1) h = WsChasma(xz, spacing);
    else h = WsBasalt(xz, spacing);
    return h;
}

float WorldHeight(float2 xz, int planet)
{
    return WorldHeightLOD(xz, planet, 1.0f);
}
// END SHARED GEOMETRY

// The first component is height. The other two are analytic derivatives
// with respect to the texture coordinate, not screen-space differences.
float3 WsNoiseSlope(float2 p)
{
    float4 h = WsLattice(p);
    float2 f = frac(p);
    float2 d = 6.0 * f * (1.0 - f);
    float2 u = f * f * (3.0 - 2.0 * f);
    float2 r = lerp(h.xz, h.yw, u.x);
    return float3(lerp(r.x, r.y, u.y), d.x * lerp(h.y - h.x, h.w - h.z, u.y),
                  d.y * (r.y - r.x));
}

// Rotate each projection to keep narrow erosion marks oblique to texel rows.
float3 WsRelief(float2 p)
{
    float3 sampleValue = WsNoiseSlope(WsTurn(p));
    return float3(sampleValue.x, dot(sampleValue.yz, float2(0.8, -0.6)),
                  dot(sampleValue.yz, float2(0.6, 0.8)));
}

// Work in the common gradient basis before perturbing the normal. A projection
// seam therefore cannot produce two competing tangent frames on a cliff.
float4 WsTriplanar(float3 p, float3 w)
{
    float3 a = WsRelief(p.zy + float2(0.35, 3.10)) * w.x;
    float3 b = WsRelief(p.xz + float2(4.17, 0.47)) * w.y;
    float3 c = WsRelief(p.xy + float2(-1.4, 8.46)) * w.z;
    return float4(a.x + b.x + c.x, b.y + c.y, a.z + c.z, a.y + b.z);
}

struct WsStone
{
    float tide;
    float grains;
    float seams;
    float rough;
    float fracture;
    float flecks;
    float3 bump;
};

WsStone WsStrata(float3 p, float3 n, float footprint, int quality)
{
    float3 w = n * n;
    w = w * w + 0.0001;
    w *= rcp(w.x + w.y + w.z);
    float4 a = WsTriplanar(p * 0.026, w);
    float4 b = WsTriplanar(p * 0.121 + a.x * 0.72, w);
    float4 c = WsTriplanar(p * 0.545 + b.x * 0.51, w);
    float4 d = 0.0;
    float4 e = 0.0;
    [branch] if (quality > 0 && footprint < 0.38)
        d = WsTriplanar(p * 2.25 + c.x * 0.34, w);
    [branch] if (quality > 1 && footprint < 0.082)
        e = WsTriplanar(p * 10.64 + d.x * 0.27, w);
    a *= WsBand(footprint, 38.0);
    b *= WsBand(footprint, 8.3);
    c *= WsBand(footprint, 1.84);
    d *= WsBand(footprint, 0.45);
    e *= WsBand(footprint, 0.094);
    WsStone m;
    m.tide = a.x * 0.72 + b.x * 0.46 + c.x * 0.27;
    // Sheet fractures and hard inclusions occupy different length scales.
    // Keep the transitions finite even under a grazing, anisotropic footprint.
    float warp = b.x + c.x * 0.62 + d.x * 0.34 + e.x * 0.17;
    float polish = abs(warp);
    float scales = WsBand(footprint, 6.3);
    float split = abs(a.x + warp * 0.48);
    float joint = 1.0 - smoothstep(0.013, 0.07 + min(0.17, 0.094 * footprint), split);
    float chip = smoothstep(0.38, 0.51, abs(c.x + 0.44 * d.x + 0.24 * e.x));
    m.fracture = joint * scales;
    m.flecks = chip * (0.28 + 0.72 * smoothstep(0.19, 0.54, polish));
    m.grains = b.x * 0.28 + c.x * 0.43 + d.x * 0.59 + e.x * 0.55;
    m.grains += 0.21 * m.flecks - 0.26 * m.fracture;
    m.seams = split;
    m.rough = saturate(0.57 + 0.22 * m.grains - 0.19 * m.tide + 0.12 * m.fracture);
    float slope = lerp(-0.72, 0.96, smoothstep(-0.09, 0.09, warp));
    m.bump = a.yzw * 0.14 + slope * (b.yzw * 0.24 + c.yzw * 0.23 + d.yzw * 0.19 + e.yzw * 0.17);
    m.bump += 0.18 * (c.yzw - 0.66 * d.yzw) * m.flecks;
    return m;
}

float3 WsPerturb(float3 n, float3 g)
{
    return normalize(n - (g - n * dot(n, g)));
}

float WsPow5(float x)
{
    float xx = x * x;
    return x * xx * xx;
}

// Correlated Smith visibility, GGX distribution and Schlick Fresnel.
float3 WsBRDF(float3 n, float3 v, float3 l, float3 diffuse, float3 f0, float roughness,
              float3 irradiance, float3 ambient, float cavity)
{
    float3 sum = l + v;
    float3 h = sum * rsqrt(max(0.000001, dot(sum, sum)));
    float nl = saturate(dot(n, l));
    float nv = max(0.022, saturate(dot(n, v)));
    float nh = saturate(dot(n, h));
    float alpha = roughness * roughness;
    float aa = alpha * alpha;
    float d = nh * nh * (aa - 1.0) + 1.0;
    float distribution = aa / max(0.0000001, 3.14159265 * d * d);
    float masking = 0.5 / max(0.0001, nl * sqrt(aa + (1.0 - aa) * nv * nv)
                                      + nv * sqrt(aa + (1.0 - aa) * nl * nl));
    float3 fresnel = lerp(f0, 1.0, WsPow5(1.0 - saturate(dot(l, h))));
    float3 direct = diffuse * (1.0 - fresnel) * 0.31830989 + distribution * masking * fresnel;
    float sky = saturate(0.54 + 0.46 * n.y + 0.12 * dot(n.xz, l.xz));
    float3 ambientFresnel = lerp(f0, max(1.0 - roughness, f0), WsPow5(1.0 - nv));
    float3 indirect = diffuse * (0.17 + sky * 0.83) + 0.53 * ambientFresnel * sky;
    return direct * nl * irradiance + indirect * ambient * cavity;
}

float3 WsGlacier(float3 p, float3 n, float3 v, float3 sun, float3 light,
                 float3 sky, float pixel, WsStone rock, float fragment)
{
    float vein = WsNoise(float2(p.x * 0.012 + p.z * 0.006, p.y * 0.032 - p.x * 0.008) + rock.tide * 0.43);
    float stain = saturate(0.48 + 0.41 * vein + 0.25 * rock.tide + 0.23 * rock.grains);
    float3 shale = lerp(float3(0.022, 0.033, 0.052), float3(0.18, 0.15, 0.127), stain * stain);
    float chute = WsNoise(float2(p.z * 0.089 + p.x * 0.071, p.y * 0.014 - p.z * 0.022) + 0.35 * rock.tide);
    float incision = smoothstep(0.34, 0.84, chute + 0.53 * vein - 0.52 * rock.grains);
    shale *= 1.0 - 0.25 * rock.fracture - 0.28 * incision + 0.36 * rock.flecks;
    float3 normal = WsPerturb(n, rock.bump);
    float elevation = smoothstep(30.0, 1120.0, p.y);
    float deposit = 0.68 * n.y + 0.32 * normal.y + elevation * 0.32;
    deposit += 0.10 * rock.tide + 0.23 * rock.grains + 0.13 * vein - 0.17 * incision;
    float snow = smoothstep(0.43, 0.61, deposit);
    float serac = (1.0 - smoothstep(64.0, 94.0, p.y)) * (1.0 - smoothstep(287.0, 335.0, abs(WsValley(p.xz))));
    float glaze = saturate(serac + (1.0 - smoothstep(1.0, 17.0, p.y)));
    float3 ice = lerp(float3(0.031, 0.176, 0.27), float3(0.28, 0.62, 0.77), stain);
    float3 base = lerp(shale, ice, glaze);
    float3 snowColor = float3(0.72, 0.825, 0.91) * (0.92 + 0.14 * rock.grains + 0.06 * vein);
    base = lerp(base, snowColor, snow);
    normal = WsPerturb(n, rock.bump * lerp(1.0, 0.29, snow));
    float roughness = lerp(0.44 + rock.rough * 0.43, 0.24, glaze);
    roughness = lerp(roughness, 0.53 + 0.24 * rock.rough, snow);
    float cavity = saturate(0.74 + 0.40 * rock.seams + 0.17 * rock.grains - 0.12 * rock.fracture);
    float3 c = WsBRDF(normal, v, sun, base, lerp(0.041, 0.018, snow), roughness, light, sky, cavity);
    #if defined(SOL_SURFACE_OPTICS)
    // The planar capture uses this same colour and normal. A detached
    // block exposes ice around its sides, with powder on the upper face.
    float frozen = max(glaze, fragment) * (1.0 - smoothstep(1.8, 14.5, pixel));
    [branch] if (frozen > 0.002)
    {
        float3 polar = normalize(lerp(normal, n, 0.31));
        float crust = snow * lerp(1.0, smoothstep(0.32, 0.93, n.y), fragment);
        c = SolIceSlab(c, p, polar, v, sun, light, sky, pixel, max(glaze, fragment),
                       crust, rock.grains, 0.0);
    }
    #endif
    float subsurface = saturate(dot(-v, sun)) * (0.40 + 0.60 * saturate(normal.y));
    c += (0.023 + 0.043 * subsurface) * float3(0.21, 0.76, 1.0) * glaze * sky;
    // Sub-pixel snow crystals disappear before their lattice aliases.
    [branch] if (pixel < 0.062 && snow > 0.05)
    {
        float spark = smoothstep(0.72, 0.95, WsNoise(p.xz * 12.0 + p.y * 11.0));
        spark *= saturate(1.0 - 16.2 * pixel) * saturate(0.5 + 0.5 * dot(normal, sun));
        c += 1.7 * spark * snow * light;
    }
    return c;
}

float3 WsOchre(float3 p, float3 n, float3 v, float3 sun, float3 light,
               float3 sky, float pixel, WsStone rock)
{
    float2 azimuth = WsTurn(p.xz);
    float fold = WsNoise(azimuth * 0.0015) * 29.0 + azimuth.x * 0.027 + azimuth.y * 0.012;
    float bandY = p.y + fold + 1.16 * rock.tide + 0.43 * rock.grains;
    float2 section = float2(bandY, azimuth.y + 0.23 * azimuth.x);
    float broad = WsNoise(section * float2(0.018, 0.0011));
    float beds = WsNoise(section * float2(0.089, 0.0035)) * WsBand(pixel, 13.0);
    float fines = WsNoise(section * float2(0.45, 0.0067)) * WsBand(pixel, 2.4);
    float trace = sin(bandY * 3.6 + 1.45 * beds) * WsBand(pixel, 1.32);
    float strata = broad * 0.58 + beds * 0.34 + fines * 0.26 + trace * 0.09 + rock.grains * 0.36;
    float tone = saturate(0.51 + 0.74 * strata + 0.15 * rock.tide);
    float3 sandstone = lerp(float3(0.136, 0.031, 0.018), float3(0.586, 0.214, 0.086), tone);
    float grit = smoothstep(0.55, 0.83, broad * 0.53 + 0.78 * beds + fines * 0.24);
    sandstone = lerp(sandstone, float3(0.74, 0.455, 0.26), grit * 0.78);
    float cut = smoothstep(0.58, 0.89, -beds - fines * 0.26 - trace * 0.17);
    float rain = WsNoise(float2(p.z * 0.081 - p.x * 0.061, 0.0093 * p.y) + 0.29 * rock.tide);
    float varnish = smoothstep(0.19, 0.74, rain + 0.18 * beds - 0.34 * rock.grains);
    sandstone *= 1.0 - cut * 0.47 - varnish * 0.32;
    sandstone *= 1.0 - rock.fracture * 0.29 + rock.flecks * 0.19;
    float slope = smoothstep(0.52, 0.91, n.y + rock.tide * 0.17 + rock.grains * 0.23);
    float3 normal = WsPerturb(n, rock.bump + float3(0.0, fines * 0.18 + trace * 0.125, 0.0));
    #if defined(SOL_SURFACE_OPTICS)
    float2 flow = float2(rock.tide, WsNoise(azimuth * 0.062) + 0.24 * rock.grains);
    float3 dunes = SolSandRipples(p, float3(1,0,0), float3(0,0,1), flow, pixel);
    float ripple = dunes.z;
    float3 duneN = WsPerturb(n, rock.bump * 0.31 + float3(dunes.x, 0, dunes.y));
    #else
    float wind = azimuth.x * 2.61 + 5.62 * rock.tide + 3.8 * WsNoise(azimuth * 0.062);
    float ripple = sin(wind) * WsBand(pixel, 2.12) + 0.53 * sin(wind * 5.6) * WsBand(pixel, 0.46);
    float3 duneN = WsPerturb(n, rock.bump * 0.31 + float3(0.137, 0.0, 0.103) * ripple);
    #endif
    normal = normalize(lerp(normal, duneN, slope));
    float3 dune = lerp(float3(0.42, 0.125, 0.046), float3(0.77, 0.405, 0.166),
                       saturate(0.53 + rock.tide * 0.42 + rock.grains * 0.48 + 0.11 * ripple));
    float apron = smoothstep(47.0, 162.0, abs(WsValley(p.xz))) * (1.0 - smoothstep(15.0, 160.0, p.y));
    float pebbles = saturate(rock.flecks * (0.24 + 0.94 * apron) + 0.17 * rock.fracture);
    dune *= 1.0 - 0.58 * pebbles;
    float3 base = lerp(sandstone, dune, slope);
    float pocket = saturate(0.68 + rock.seams * 0.56 + rock.grains * 0.16 - 0.22 * cut);
    float roughness = 0.57 + 0.29 * rock.rough;
    return WsBRDF(normal, v, sun, base, 0.039, roughness, light, sky, pocket);
}

// Trace the finite, displaced fjord itself. Moving landmarks stay attached to
// their reflections under side slip, bank and changes in observer altitude.
// Only the smooth first four elevation bands survive the reflection footprint.
float3 WsFjordMirror(float3 p, float3 ray, float3 sun, float3 light, float3 sky,
                     int quality, float3 reflected)
{
    // Keep the sample sequence independent of the camera and screen position.
    // Shifting it with distance to bank creates moving bands in reflected ice.
    float march = quality > 1 ? 42.0 : 61.0;
    float ratio = quality > 2 ? 1.43 : quality > 1 ? 1.67 : 1.87;
    float last = 0.0;
    float clearance = 23.0;
    float visibility = 0.0;
    float distanceToRock = 0.0;
    int budget = quality > 2 ? 14 : quality > 1 ? 10 : quality > 0 ? 8 : 6;
    [loop] for (int i = 0; i < budget; ++i)
    {
        float3 trial = p + ray * march;
        float h = WsFjord(trial.xz, 64.0);
        float gap = trial.y - h;
        float cone = 1.0 + 0.019 * march;
        float weight = saturate(0.50 - 0.5 * gap / cone);
        if (weight > visibility)
        {
            visibility = weight;
            distanceToRock = lerp(last, march, saturate(clearance / max(0.001, clearance - gap)));
        }
        last = march;
        clearance = gap;
        march = march * ratio + 7.0;
        if (visibility > 0.995 || trial.y > 2350.0) break;
    }
    [branch] if (visibility > 0.0)
    {
        // Reflected cliffs use a lower-frequency rock/snow mask. Evaluating
        // the slope between adjacent tracing samples would reveal every step.
        float3 hit = p + distanceToRock * ray;
        float tilt = WsNoise(hit.xz * 0.0047 + hit.y * 0.0027);
        float ice = smoothstep(0.27, 0.73, 0.21 + hit.y * 0.00059 + tilt * 0.49);
        float3 base = lerp(float3(0.035, 0.061, 0.091), float3(0.48, 0.64, 0.79), ice);
        float3 hill = base * (sky * 0.69 + 0.13 * saturate(dot(-ray.xz, sun.xz)) * light);
        reflected = lerp(reflected, hill, visibility * exp2(-distanceToRock * 0.00029));
    }
    return reflected;
}

float3 WsWater(float3 p, float3 v, float3 sun, float3 light, float3 sky,
               float pixel, float time, int quality, float bed)
{
    float2 q = WsTurn(p.xz);
    float3 broad = WsNoiseSlope(q * float2(0.048, 0.14) + float2(0.064, 0.12) * time);
    float3 wave = WsNoiseSlope(q * float2(0.23, 0.69) + broad.x * 0.4 - float2(0.12, 0.16) * time);
    float3 ripple = WsNoiseSlope(q * float2(0.82, 3.38) + wave.x * 0.52 + float2(0.21, 0.71) * time);
    float2 bend = 0.009 * broad.yz + 0.014 * wave.yz * WsBand(pixel, 3.13);
    bend += 0.012 * ripple.yz * WsBand(pixel, 0.61);
    bend *= float2(0.66, 1.0);
    bend = float2(dot(bend, float2(0.8, -0.6)), dot(bend, float2(0.6, 0.8)));
    #if defined(SOL_SURFACE_OPTICS)
    // Calm, sheltered water keeps weaker ripples than the open ocean.
    float range = length(SolEye - p);
    float width = min(pixel, 2.7 * max(0.001, range * SolLens().y * SolInv.y));
    float4 trains = SolWaveTrains(p, float3(1, 0, 0), float3(0, 0, 1),
                                   float2(broad.x, wave.x), time * SolMotion, width);
    bend -= 0.402 * trains.xy;
    bend *= lerp(.18, 1.0, smoothstep(.006, .076, abs(v.y)));
    #endif
    float3 n = normalize(float3(bend.x, 1.0, bend.y));
    float3 reflected = reflect(-v, n);
    reflected.y = abs(reflected.y);
    float3 mirror;
    #if defined(SOL_SURFACE_OPTICS)
    float3 dome = SolWaterDome(v, reflected, range);
    [branch] if (quality >= 2 && SolEye.y < 2080.0)
    {
        mirror = SolWaterMirror(v, reflected, range, width, dome);
        [branch] if (SolEye.y > 1270.0)
        {
            float3 remote = WsFjordMirror(p, reflected, sun, light, sky, quality, dome);
            mirror = lerp(mirror, remote, smoothstep(1270.0, 2080.0, SolEye.y));
        }
    }
    else mirror = WsFjordMirror(p, reflected, sun, light, sky, quality, dome);
    float4 interfaceRay = SolThrough(v, n, 1.333);
    float3 refracted = interfaceRay.xyz;
    #else
    mirror = WsFjordMirror(p, reflected, sun, light, sky, quality, SolarSkyReflection(reflected));
    float3 refracted = refract(-v, n, 1.0 / 1.333);
    #endif
    float beginning = max(0.0, -bed);
    float travel = beginning / max(0.01, -refracted.y);
    float3 shelf = p + travel * refracted;
    float bottom = WsFjord(shelf.xz, 64.0);
    travel = max(0.0, 0.32 * travel + 0.68 * bottom / min(-0.01, refracted.y));
    float3 transmission = exp(-float3(0.196, 0.071, 0.049) * travel);
    shelf = p + travel * refracted;
    float sand = 0.5 + 0.31 * WsNoise(shelf.xz * 0.28) * WsBand(pixel, 3.57)
                     + 0.18 * WsNoise(shelf.xz * 1.41) * WsBand(pixel, 0.71);
    float3 shallow = lerp(float3(0.02, 0.192, 0.203), float3(0.25, 0.64, 0.66), sand);
    float3 deep = float3(0.0027, 0.029, 0.076);
    float3 water = lerp(deep, shallow, transmission) * (sky + light * 0.193);
    #if defined(SOL_SURFACE_OPTICS)
    float slope2 = .00122 + .00148 * trains.w + .0074 * smoothstep(.21, 4.5, width);
    float glitter = SolGlint(n, v, sun, 1.333, slope2);
    float3 result = lerp(water, mirror, interfaceRay.w) + light * glitter;
    #else
    float fresnel = 0.0204 + 0.9796 * WsPow5(1.0 - saturate(dot(n, v)));
    float3 result = lerp(water, mirror, fresnel);
    float glare = pow(saturate(dot(reflected, sun)), 1400.0);
    result += light * (2.74 * glare) * (0.10 + 0.90 * fresnel);
    #endif
    float slush = (1.0 - smoothstep(0.4, 8.4, beginning)) * smoothstep(-0.28, 0.76, 0.58 * broad.x + wave.x);
    float foam = (1.0 - smoothstep(1.0, 13.0, beginning));
    foam *= smoothstep(0.54, 0.76, wave.x + 0.34 * ripple.x + 0.27 * sin(0.64 * beginning - time * 0.86));
    float3 froth = (sky + 0.15 * light) * float3(0.67, 0.78, 0.87);
    return lerp(result, froth, saturate(0.65 * slush + foam));
}

// Jittered basalt rafts. The two smallest squared distances leave bright
// seams along cell edges. Irregular advection breaks the regular polygons.
float WsRaft(float2 p)
{
    float2 cell = floor(p);
    float2 f = frac(p);
    float2 nearest = 9.0;
    [loop] for (uint i = 0u; i < 9u; ++i)
    {
        float2 offset = float2(i % 3u, i / 3u) - 1.0;
        float2 jitter = 0.41 * WsLattice(cell + offset).xy;
        float2 delta = offset + 0.50 + jitter - f;
        float d = dot(delta, delta);
        nearest = float2(min(d, nearest.x), min(nearest.y, max(d, nearest.x)));
    }
    return nearest.y - nearest.x;
}

float3 WsIncandescence(float hot)
{
    float h = saturate(hot);
    float hh = h * h;
    return float3(7.1 * hh + 0.52 * h, 1.65 * hh * hh, 0.187 * hh * hh * hh);
}

float3 WsLava(float3 p, float3 v, float3 sky, float pixel, float time, int quality)
{
    float2 q = p.xz + float2(0.0, time * 1.85);
    float a = WsNoise(q * float2(0.017, 0.0087) + float2(2.72, 7.2));
    float b = WsNoise(WsTurn(q) * 0.039 - time * 0.019);
    float c = WsNoise(q * float2(0.124, 0.046) + float2(a, b) * 0.62);
    float d = WsNoise(WsTurn(q) * 0.43 + c * 0.58) * WsBand(pixel, 2.4);
    float braid = abs(a + b * 0.53 + c * 0.27 + d * 0.12);
    float drift = WsNoise(WsTurn(q) * 0.0067 + float2(0.72, 2.1));
    float width = 0.36 + 0.23 * drift;
    float channel = 1.0 - smoothstep(0.015, width, braid);
    float2 distortion = float2(b + 0.57 * c, a - 0.61 * c) * 0.74 + 0.16 * d;
    float edge = WsRaft(q * float2(0.062, 0.036) + distortion);
    float gap = 0.092 + 0.042 * b + 0.025 * c;
    float vein = 1.0 - smoothstep(0.009, gap, edge);
    vein *= smoothstep(-0.24, 0.56, drift + 0.64 * b + 0.51 * d) * WsBand(pixel, 4.3);
    float grit = WsNoise(q * 1.37 + distortion) * WsBand(pixel, 0.79);
    float flow = saturate(0.075 + 0.72 * channel + 0.217 * c + 0.158 * d + 0.12 * grit + 0.12 * drift);
    float hot = saturate(flow + vein * (0.68 - 0.27 * channel));
    // Blend toward the unresolved mean when the river is a sliver in the frame.
    hot = lerp(0.46 + 0.12 * drift, hot, WsBand(pixel, 58.0));
    float plate = 1.0 - smoothstep(0.17, 0.36, hot);
    float3 molten = WsIncandescence(hot);
    float3 crust = float3(0.049, 0.035, 0.038) * (0.57 + 0.36 * c + 0.26 * d + 0.12 * grit);
    float fresnel = WsPow5(1.0 - saturate(v.y + 0.17 * d));
    float3 reflection = sky * (0.013 + 0.12 * fresnel) * (0.22 + 0.78 * plate);
    return molten + crust + reflection + float3(0.115, 0.012, 0.001) * (0.29 + channel);
}

float3 WsVolcano(float3 p, float3 n, float3 v, float3 sun, float3 light, float3 sky, float pixel,
                 float time, WsStone rock)
{
    float2 q = WsTurn(p.xz);
    float seam = WsNoise(float2(q.x * 0.016, q.y * 0.023 + p.y * 0.006) + 0.36 * rock.tide);
    float sulfur = smoothstep(0.55, 0.95, seam + 0.20 * rock.tide + 0.32 * rock.grains);
    float glass = saturate(0.56 + 0.39 * rock.tide + 0.22 * rock.grains);
    float3 base = lerp(float3(0.014, 0.013, 0.019), float3(0.095, 0.064, 0.053), glass);
    float vapor = 0.77 + 0.21 * sin(0.49 * time + 3.12 * seam + p.y * 0.031);
    base = lerp(base, float3(0.23, 0.144, 0.057), sulfur * vapor);
    base *= 1.0 - 0.41 * rock.fracture + 0.31 * rock.flecks;
    float rough = 0.31 + 0.48 * rock.rough;
    float3 normal = WsPerturb(n, rock.bump * 1.22);
    float pocket = saturate(0.63 + 0.43 * rock.seams + 0.16 * rock.grains);
    float3 basalt = WsBRDF(normal, v, sun, base, 0.061, rough, light, sky, pocket);
    float crack = WsNoise(WsTurn(q) * 0.0036);
    float reef = WsNoise(p.xz * 0.0083 + float2(0.95, -0.2));
    float vent = WsVentRadius(p.xz, 0.068 * crack + 0.029 * reef + 0.009 * WsNoise(q * 0.024));
    float artery = WsNoise(p.xz * 0.0072 + float2(1.6, -4.7) + 0.058 * rock.tide);
    float thin = abs(artery + 0.15 * seam + 0.044 * rock.grains);
    float stream = 1.0 - smoothstep(0.012, 0.056, thin);
    float pulse = 0.86 + 0.14 * sin(time * 0.86 - p.y * 0.027 + 2.4 * seam);
    float pool = 1.0 - smoothstep(0.143, 0.193, vent + rock.tide * 0.038);
    float run = stream * max(1.0 - smoothstep(0.135, 0.65, vent), 0.67 * smoothstep(0.12, 0.62, reef));
    float source = smoothstep(0.75, 0.98, -seam + 0.14 * rock.grains);
    float lava = saturate((pool + run + 0.38 * source) * pulse * (0.91 + 0.28 * rock.grains));
    float heat = exp2(-max(0.0, p.y) * 0.048);
    heat *= 0.42 + 0.58 * saturate(1.0 - normal.y);
    float3 bounce = float3(0.72, 0.082, 0.012) * heat * (0.66 + 0.29 * rock.tide + 0.17 * rock.grains);
    return basalt + WsIncandescence(lava) + bounce;
}

// The terrain mesh clamps the magma surface to zero. The interpolated height
// of a mixed triangle consequently cannot identify its shoreline. Reconstruct
// the original ground at the fragment, then keep high protruding solids dry.
// All breakup is anchored to the valley in metres, independent of the lens.
float WsBasaltCoverage(float3 p, float pixel)
{
    float cover = 1.0;
    [branch] if (p.y < 2.0)
    {
        float bed = WsBasalt(p.xz, 1.0);
        float2 q = WsTurn(p.xz);
        float lip = WsNoise(q * 0.237 + float2(-3.1, 2.45)) * WsBand(pixel, 4.2);
        float grain = WsNoise(p.xz * 0.647 + lip * 0.44) * WsBand(pixel, 1.55);
        float shoreLevel = 0.117 + 0.069 * lip + 0.039 * grain;
        float level = max(lerp(bed, p.y, 0.085), p.y * 0.51);
        float width = 0.28 + min(0.48, pixel * 0.28);
        cover = smoothstep(0.0, width, level - shoreLevel);
    }
    return cover;
}

// sunVisibility includes the host's cascaded terrain shadows and cloud field.
// Output is unexposed linear HDR for aerial perspective, bloom and tone mapping.
float3 WorldShade(float3 p, float3 geomNormal, float3 eye, float3 sunDir, float3 lightColor,
                  float3 skyAmbient, float sunVisibility, float t, int planet, int quality, float fragment)
{
    float3 toEye = eye - p;
    float3 v = toEye * rsqrt(max(0.000001, dot(toEye, toEye)));
    float3 n = normalize(geomNormal + float3(0.0, 0.0001, 0.0));
    float3 light = lightColor * saturate(sunVisibility);
    float dx = length(ddx(p));
    float dy = length(ddy(p));
    // Bound anisotropy without erasing detail along the shorter screen axis.
    float pixel = max(0.76 * min(dx, dy), 0.32 * max(dx, dy));
    float3 radiance = 0.0;
    // On a coarse clipmap the first triangle containing a dry vertex would
    // otherwise erase a whole triangular bay. Reuse the refracted bed lookup
    // to recover the shoreline inside low, mixed land/water triangles.
    float edgeBand = min(78.0, max(0.0, eye.y - 180.0) * 0.033);
    float bed = 1e4;
    [branch] if (planet == 0 && p.y < 0.05 + edgeBand)
        bed = WsFjord(p.xz, 64.0);
    [branch] if (planet == 0 && fragment < 0.5 && (p.y < 0.05 || bed < -p.y * 0.14))
    {
        radiance = WsWater(float3(p.x, 0.0, p.z), v, sunDir, light, skyAmbient, pixel, t, quality, bed);
    }
    else if (planet == 2)
    {
        float coverage = WsBasaltCoverage(p, pixel);
        [branch] if (coverage < 1.0)
            radiance = WsLava(p, v, skyAmbient, pixel, t, quality);
        [branch] if (coverage > 0.0)
        {
            WsStone rock = WsStrata(p, n, pixel, quality);
            float3 solid = WsVolcano(p, n, v, sunDir, light, skyAmbient, pixel, t, rock);
            // A thin, hot rind radiates between new melt and cold basalt.
            float rind = 4.0 * coverage * (1.0 - coverage);
            radiance = lerp(radiance, solid, coverage) + rind * float3(0.36, 0.042, 0.003);
        }
    }
    else
    {
        WsStone rock = WsStrata(p, n, pixel, quality);
        [branch] if (planet == 0)
            radiance = WsGlacier(p, n, v, sunDir, light, skyAmbient, pixel, rock, fragment);
        else
            radiance = WsOchre(p, n, v, sunDir, light, skyAmbient, pixel, rock);
    }
    return max(0.0, radiance);
}

#endif
