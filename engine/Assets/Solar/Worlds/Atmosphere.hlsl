#ifndef WSPACE_SOLAR_ATMOSPHERE_INCLUDED
#define WSPACE_SOLAR_ATMOSPHERE_INCLUDED

// Scene-linear, Y-up tangent frame, metres. The planet centre is (0,-R,0).
// All entry points are free of renderer-specific bindings. The sky can run
// at native resolution and the premultiplied cloud pass on a smaller grid.
struct SolarAir
{
    float3 eye;
    float3 sun;
    float3 light;
    float3 ambient;
    float radius;
    float time;
    int planet;
    int quality;
    float altitude;
    float3 rayleigh;
    float3 aerosol;
    float3 scatterAlbedo;
    float2 scaleHeight;
    float3 irradiance;
    float3 east,radial,north;
    float survey;
    int weather;
};

float SaHeight(float3 p, float radius)
{
    // Rationalize sqrt(r²+2ry+p²)-r to retain metre precision near sea level.
    float q = 2.0 * radius * p.y + dot(p, p);
    return q / (radius + sqrt(max(0.0, radius * radius + q)));
}

SolarAir SolarAirSetup(float3 eye, float3 sunDir, float3 lightColor, float3 skyAmbient,
                       float radius, float t, int planet, int quality)
{
    SolarAir a;
    a.eye = eye;
    a.sun = sunDir;
    a.light = max(0.0, lightColor);
    a.ambient = max(0.0, skyAmbient);
    a.radius = radius;
    a.time = t;
    a.planet = planet;
    a.quality = quality;
    a.altitude = SaHeight(eye, radius);
    a.east=a.radial=a.north=0;
    a.survey = 0;
    a.weather = 0;
    // Extinction at sea level (m^-1), and exponential scale heights (m).
    // The two non-terrestrial profiles are art-directed for navigable skies.
    a.rayleigh = (planet == 0 ? float3(5.80, 13.55, 33.10) :
                  planet == 1 ? float3(1.38, 2.30, 4.32) :
                                float3(11.5, 16.4, 20.1)) * 1e-6;
    a.aerosol = (planet == 0 ? float3(3.9, 3.9, 3.9) :
                 planet == 1 ? float3(26.0, 31.0, 38.0) :
                               float3(55.0, 75.0, 112.0)) * 1e-6;
    a.scatterAlbedo = planet == 0 ? float3(0.94, 0.94, 0.94) :
                      planet == 1 ? float3(0.95, 0.72, 0.51) : float3(0.82, 0.61, 0.36);
    a.scaleHeight = planet == 0 ? float2(8150.0, 1410.0) :
                    planet == 1 ? float2(11100.0, 6200.0) : float2(9850.0, 5640.0);
    a.irradiance = planet == 0 ? float3(7.1, 9.4, 14.7) :
                   planet == 1 ? float3(7.1, 3.9, 2.68) : float3(9.7, 4.75, 1.89);
    return a;
}

// Keep the scatter coordinate system radial as the surface grid moves.
// High plateaux and volcanoes can be well above the local cloud deck.
SolarAir SolarAirSurvey(SolarAir a,float datum,float3 east,float3 radial,float3 north,int weather)
{
    a.survey=1;
    a.east=east;a.radial=radial;a.north=north;
    a.weather=weather;
    a.eye = float3(0, a.eye.y + max(0, datum), 0);
    a.radius -= max(0, datum);
    a.altitude = a.eye.y;
    if (a.planet == 1) {
        a.aerosol *= weather==1?.246:weather==2?.94:.357;
        a.irradiance *= float3(1.85,2.25,2.85);
    } else {
        a.aerosol *= weather==1?.76:weather==2?1.62:1.11;
        a.irradiance *= float3(1.22,1.23,1.13);
    }
    return a;
}

// Parametric intersection with a spherical shell. An empty interval has y < x.
// Choosing the well-conditioned quadratic root first avoids cancellation in
// the near distance when the observer is only a few metres above the surface.
float2 SaShell(float3 eye, float3 ray, float radius, float height)
{
    float b = dot(eye, ray) + radius * ray.y;
    float c = dot(eye, eye) + 2.0 * radius * (eye.y - height) - height * height;
    float disc = b * b - c;
    float q = -b - (b >= 0.0 ? 1.0 : -1.0) * sqrt(max(0.0, disc));
    float u = abs(q) > 0.001 ? c / q : -b;
    return disc < 0.0 ? float2(1.0, -1.0) : float2(min(q, u), max(q, u));
}

float SaPhase(float mu, float g)
{
    float k = max(0.001, 1.0 + g * g - 2.0 * g * mu);
    return 0.07957747 * (1.0 - g * g) * rsqrt(k) / k;
}

float4 SaCorners(uint baseIndex)
{
    uint4 r = baseIndex + uint4(0u, 0x9e3779b1u, 0x85ebca77u, 0x24234428u);
    r = (r ^ (r >> 16)) * 0x7feb352du;
    r = (r ^ (r >> 15)) * 0x846ca68bu;
    return float4(r >> 9) * (1.0 / 8388608.0);
}

float SaNoise2(float2 p)
{
    uint2 c = asuint((int2)floor(p));
    float4 h = SaCorners(c.x * 0x9e3779b1u + c.y * 0x85ebca77u + 0x76473213u);
    float2 u = frac(p);
    u *= u * (3.0 - 2.0 * u);
    float2 v = lerp(h.xz, h.yw, u.x);
    return lerp(v.x, v.y, u.y);
}

float SaNoise3(float3 p)
{
    uint3 c = asuint((int3)floor(p));
    uint seed = c.x * 0x9e3779b1u + c.y * 0x85ebca77u + c.z * 0x68bc21ebu + 0x7f4a7c15u;
    float4 v0 = SaCorners(seed);
    float4 v1 = SaCorners(seed + 0x68bc21ebu);
    float3 u = frac(p);
    u *= u * (3.0 - 2.0 * u);
    float4 h = lerp(v0, v1, u.z);
    float2 v = lerp(h.xz, h.yw, u.x);
    return lerp(v.x, v.y, u.y);
}

// Approximate the slant column of an exponential atmosphere on a sphere.
// At positive elevation this interpolates between the vertical column and
// its finite tangent limit. Negative elevation uses the altitude at closest
// approach, plus a smooth occultation window for the finite solar disc.
float3 SaSunTransmittance(SolarAir a, float h, float elevation, float2 density)
{
    float r = a.radius + h;
    float below = min(0.0, elevation);
    float dip = sqrt(saturate(h * (r + a.radius) / (r * r)));
    float lit = smoothstep(-0.012, 0.008, elevation + dip);
    float2 tangent = sqrt(0.63662 * a.scaleHeight / r);
    float mu = max(0.0, elevation);
    float2 slant = 2.0 / (mu + sqrt(mu * mu + 4.0 * tangent * tangent));
    float fall = r * below * below / (1.0 + sqrt(saturate(1.0 - below * below)));
    float2 peak = density * exp2(min(24.0, 1.442695 * fall / a.scaleHeight));
    float2 path = a.scaleHeight * peak * slant * (1.0 + saturate(-below / (2.0 * tangent)));
    float3 extinction = a.rayleigh * path.x + a.aerosol * path.y;
    return exp2(-1.442695 * extinction) * lit;
}

// A ray meets each curtain at one continuous height. Giving the folded
// sheets an analytic vertical emission profile avoids visible horizontal
// slices when the camera flies under them.
float3 SaDrape(SolarAir a, float3 ray, float limit, float2 bearing, float fold, float layer)
{
    float2 wind = float2(0.051, 0.024) * a.time;
    float2 uv = bearing + float2(3.7, 1.6) * layer;
    float tucks = SaNoise2(uv * 12.8 + wind * 0.73 + fold * 1.32);
    float pleats = SaNoise2(uv * 42.0 + wind + tucks * 1.15);
    float radius = 296000.0 + layer * 52900.0 + 134500.0 * (fold - 0.50)
                 + (tucks - 0.50) * 21400.0 + (pleats - 0.5) * 6200.0;
    float2 dir = ray.xz * rsqrt(max(1e-6, dot(ray.xz, ray.xz)));
    float b = dot(a.eye.xz, dir);
    float discriminant = radius * radius - dot(a.eye.xz, a.eye.xz) + b * b;
    float t = (sqrt(max(0.0, discriminant)) - b) / max(0.001, length(ray.xz));
    float altitude = SaHeight(a.eye + ray * t, a.radius);
    float r = SaNoise2(uv * 5.3 - wind * 0.67);
    float height = (altitude - 89800.0) / (57000.0 + r * 41000.0);
    float hair = SaNoise2(uv * 176.0 - wind * 2.78 + 0.95 * pleats);
    float threads = 0.17 + 0.64 * pleats + 0.41 * hair;
    float falloff = exp2(-3.80 * max(0.0, height)) * smoothstep(-0.043, 0.13, height);
    float border = exp2(-21.0 * abs(height - 0.13));
    float3 lower = float3(0.058, 0.96, 0.58);
    float3 upper = float3(0.46, 0.105, 0.85);
    float3 hue = lerp(lower, upper, smoothstep(0.24, 0.84, height));
    float visible = t > 0.0 && t < limit && discriminant > 0.0 ? 1.0 : 0.0;
    return visible * (falloff + border * 0.43) * hue * threads * (0.26 + 1.04 * r);
}

float3 SaAurora(SolarAir a, float3 ray, float limit)
{
    float3 glow = 0.0;
    float strength = (1.0 - smoothstep(-0.024, 0.37, a.sun.y))
                   * (1.0 - smoothstep(54000.0, 124000.0, a.altitude));
    if(a.survey>0){
        // WMM2025 centred dipole. This proxy is an auroral oval, not a
        // geomagnetic activity forecast. It also controls water reflections.
        float3 axis=float3(-.15286254,.98710835,-.04743583);
        float3 direction=normalize(a.radial+.058*(a.east*ray.x+a.north*ray.z));
        float pole=abs(dot(axis,direction));
        float oval=smoothstep(.772,.904,pole)*(1-.826*smoothstep(.948,.999,pole));
        strength*=oval*(1-smoothstep(-.151,.015,a.sun.y));
    }
    [branch] if (a.planet == 0 && strength > 0.001 && ray.y > 0.034 && ray.y < 0.999)
    {
        float2 az = ray.xz * rsqrt(max(1e-6, dot(ray.xz, ray.xz)));
        float2 p = a.eye.xz + az * 316000.0;
        float2 bearing = p * rsqrt(max(0.001, dot(p, p)));
        float fold = SaNoise2(bearing * 3.74 + float2(0.028, 0.059) * a.time);
        float distantFold = SaNoise2(bearing.yx * 4.83 + float2(0.023, -0.024) * a.time);
        glow = SaDrape(a, ray, limit, bearing, fold, 0.0)
             + 0.39 * SaDrape(a, ray, limit, bearing, distantFold, 1.0);
    }
    return glow * strength * 1.56;
}

float3 SaSolarDisc(float mu, int planet)
{
    float limb = smoothstep(0.999938, 0.999968, mu);
    float halo = exp2(-max(0.0, 1.0 - mu) * 657.0);
    float3 color = planet == 0 ? float3(1.0, 0.94, 0.79) :
                   planet == 1 ? float3(0.90, 0.86, 1.0) : float3(1.0, 0.78, 0.43);
    return color * (limb * 28.0 + 1.15 * halo);
}

// Thin, detached ice filaments near 68 km. The layer follows the sphere
// and can remain sunlit after the local ground has entered shadow. The
// individual features and amount of ice are fitted, not live observations.
Texture3D<float4> _SolMist;
float4 SaTwilightIce(SolarAir a,float3 ray,float limit) {
    if(a.weather==1 || a.altitude>66100 || a.sun.y<-.248 || ray.y<-.06)return 0;
    float2 shell=SaShell(a.eye,ray,a.radius,68400);
    float t=shell.y;
    if(t<0 || t>=limit)return 0;
    float3 pos=ray*t+float3(0,a.radius+a.altitude,0);
    float3 world=a.radial*pos.y+a.east*pos.x+a.north*pos.z;
    float3 advect=float3(-world.z,0,world.x)*(38*a.time/a.radius);
    float3 p=(world-advect)/738000;
    float4 large=_SolMist.SampleLevel(sol_linear_repeat_sampler,p,.23);
    float3 uv=p*float3(3.08,7.847,3.08)+float3(.085,.305,.11)*large.gbr;
    float4 plume=_SolMist.SampleLevel(sol_linear_repeat_sampler,uv,.49);
    float4 small=_SolMist.SampleLevel(sol_linear_repeat_sampler,uv*3.69+.137*plume.bgr,.69);
    float streak=.548*plume.b+.247*plume.r+.205*small.b+.092*(small.g-.5);
    float cover=smoothstep(.321,.706,large.b+.173*(large.r-.5));
    float density=cover*smoothstep(.493,.743,streak);
    float grazing=smoothstep(-.051,.086,ray.y);
    float fall=1-smoothstep(42800,65600,a.altitude);
    float thickness=(a.weather==2?.451:.318)*density*fall*grazing;
    float elevated=dot(normalize(pos),a.sun);
    float sun=smoothstep(-.221,-.103,elevated);
    float dusk=(1-smoothstep(-.108,.176,a.sun.y));
    float rim=pow(saturate(dot(ray,a.sun)),6);
    float3 hue=lerp(float3(.83,.828,.838),float3(1,.548,.368),dusk);
    hue=lerp(hue,float3(.492,.691,1),saturate(.86*rim+.21*dusk)*sun);
    float3 light=(.009+sun*(.638+.298*dusk+.585*rim))*hue;
    return float4(light,thickness);
}
// The narrow forward lobe of suspended Martian dust favours blue at low
// solar elevation. Preserve the ochre diffuse field in the opposite azimuth.
float3 SaMarsForward(SolarAir a,float3 color,float3 transmission,float mu,float3 ray) {
    float day=smoothstep(-.181,-.009,a.sun.y);
    float sunset=day*(1-smoothstep(.068,.284,a.sun.y));
    float spectator=1-smoothstep(17000,45400,a.altitude);
    float optical=saturate(1-dot(transmission,float3(.266,.517,.217)));
    float beam=exp2(-max(0,1-mu)*16.2);
    float core=exp2(-max(0,1-mu)*95);
    float forward=saturate(.982*beam+.33*core);
    float luma=dot(color,float3(.213,.715,.072));
    float3 blue=float3(.335,.786,1.561)*(.043+.91*luma);
    blue+=float3(.139,.331,.635)*(.61*core+.13*beam);
    float weight=spectator*forward*sunset*smoothstep(.011,.212,optical);
    float3 mid=lerp(float3(.936,.393,.204),float3(1.157,.735,.469),smoothstep(-.034,.19,a.sun.y));
    color+=mid*(.040+.104*saturate(ray.y))*day*optical*spectator;
    return lerp(color,blue,weight);
}
float3 SaSurveySun(SolarAir a,float3 ray) {
    float dist=length(ray-a.sun);
    float px=max(.00001,SolInv.y*2*SolLens().y);
    float radius=_SolF[70].x;
    float centre=1-smoothstep(radius-.605*px,radius+.605*px,dist);
    float glow=exp2(-dist*dist*494);
    float inner=exp2(-dist*dist*4460);
    float3 warm=float3(1,.962,.844);
    if(a.planet==1)warm=lerp(float3(.501,.776,1.117),warm,smoothstep(.048,.25,a.sun.y));
    return warm*(centre*45+1.14*inner+.343*glow);
}

#if defined(SOL_MEASURED_SKY)
// Three broad visible channels averaged over Brion et al. (1998) at 295 K
// for an assumed vertical column of 300 DU. See ATMOSPHERES.md.
static const float3 SaOzoneDepth=float3(.03012655,.02451467,.00328151);

float SaOzonePath(float altitude,float elevation,float radius,float above) {
    // Above a descending tangent the solar path crosses part of the layer
    // twice. The angular floor models the finite thickness near a tangent.
    float down=min(0,elevation);
    float tangent=altitude-(radius+altitude)*down*down/(1+sqrt(saturate(1-down*down)));
    float x=saturate((tangent-10000)/30000);
    float top=1-x*x*x*(10+x*(6*x-15));
    float slant=rsqrt(max(0,elevation)*max(0,elevation)+2*max(4500,25000-tangent)/radius);
    return slant*(above+2*max(0,top-above));
}
#endif

// Density-weighted optical depth, single scattering, and direct solar limb.
// Distance is measured along the normalized ray. Set it to 1e9 for open sky.
float3 SolarAerial(SolarAir a, float3 ray, float distanceToScene, float3 background, bool isSky)
{
    float2 outer = SaShell(a.eye, ray, a.radius, 99500.0);
    float2 ground = SaShell(a.eye, ray, a.radius, 0.0);
    float surface = ground.y > ground.x && ground.x > 0.0 ? ground.x : 1e9;
    float t0 = max(0.0, outer.x);
    float t1 = min(outer.y, min(surface, distanceToScene));
    float mu = clamp(dot(ray, a.sun), -1.0, 1.0);
    float3 transmission = 1.0;
    float3 color = 0.0;
    [branch] if (t1 > t0)
    {
        float span = t1 - t0;
        int count = a.quality == 0 ? 4 : a.quality == 1 ? 6 : a.quality == 2 ? 8 : 12;
        if (span < 12000.0) count = min(count, span < 2200.0 ? 1 : 3);
        float inv = rcp((float)count);
        // Quadratic spacing increases sampling density at the lower end of a
        // sloping ray. A grazing orbital chord remains approximately uniform.
        float closest = -dot(a.eye, ray) - a.radius * ray.y;
        float pivot = saturate((closest - t0) / max(0.5, span));
        float molecular = 0.0596831 * (1.0 + mu * mu);
        float particle = SaPhase(mu, a.planet == 0 ? 0.734 : a.planet == 1 ? 0.57 : 0.66);
        float previous = 0.0;
        [loop] for (int i = 0; i < count; ++i)
        {
            float f = (i + 1.0) * inv;
            float next = f * (f + 2.0 * pivot * (1.0 - f));
            float dt = (next - previous) * span;
            float3 p = a.eye + ray * (t0 + 0.5 * (next + previous) * span);
            previous = next;
            float h = max(0.0, SaHeight(p, a.radius));
            float2 density = exp2(-1.442695 * h / a.scaleHeight);
            float elevation = (dot(p, a.sun) + a.radius * a.sun.y) / (a.radius + h);
            float3 gas=0;
            float3 pathAbsorb=0;
#if defined(SOL_MEASURED_SKY)
            [branch] if(a.survey>0) {
                // The intersection frame follows negative relief (the floor
                // is still opaque). Optical density follows the true datum.
                float altitude=h+min(GeoDatum,0);
                float u=saturate((altitude+12000)/112000);
                float2 uv=float2((.5+511*u)/512,.25+.5*a.planet);
                float4 measured=_SolTerrestrial.SampleLevel(sol_linear_clamp_sampler,uv,0);
                density.x=measured.x;
                a.scaleHeight.x=measured.y;
                if(altitude<0)density.y=exp2(-.949*altitude/a.scaleHeight.y);
                if(a.planet==0){
                    gas=SaOzoneDepth*measured.z;
                    pathAbsorb=SaOzoneDepth*SaOzonePath(altitude,elevation,a.radius,measured.w);
                }
            }
#endif
            float3 toSun = SaSunTransmittance(a, h, elevation, density)*exp2(-1.442695*pathAbsorb);
            float3 r = a.rayleigh * density.x;
            float3 m = a.aerosol * density.y;
            float3 extinction = max(1e-11, r + m + gas);
            float3 stepT = exp2(-1.442695 * extinction * dt);
            float3 source = (molecular * r + particle * m * a.scatterAlbedo) * a.irradiance * toSun;
            // Broad multiple-scattering fill, attenuated beyond the terminator.
            float day = smoothstep(-0.21, 0.14, elevation);
            source += (r + m) * (0.20 + 0.80 * day) * a.ambient * (a.planet == 0 ? 0.175 : 0.32);
            color += transmission * (1.0 - stepT) * source / extinction;
            transmission *= stepT;
        }
    }
    [branch] if (isSky)
    {
        float visible = surface > min(distanceToScene, 9.9e8) ? 1.0 : 0.0;
        float clear = (transmission.x + transmission.y + transmission.z) * 0.3333333;
        float daylight = smoothstep(-0.10, 0.14, a.sun.y);
        // Star contrast is lost to daylight at the surface. Above the
        // atmosphere only the physical optical path should veil the limb.
        float observerInAir = 1.0 - smoothstep(12000.0, 104000.0, a.altitude);

#if defined(SOL_EVENT_SKY)
        float nocturne=0;
        [branch] if(SolEclipse){
            float coverage=_SolF[24].w;
            nocturne=smoothstep(.984,.99997,coverage);
            // A long tangent sees the sunlit atmosphere outside the shadow,
            // even when no direct sunlight reaches the local ground.
            float nearAir=observerInAir*smoothstep(-.11,.1,a.sun.y);
            float rim=exp2(-11.3*abs(ray.y+.017));
            color*=lerp(1,EcDay(coverage),nearAir);
            color+=nearAir*nocturne*float3(.291,.082,.022)*rim*(.72+.28*mu);
        }
        daylight*=1-nocturne;
#endif
        background *= lerp(1.0, pow(saturate(clear), 21.0), daylight * observerInAir);
        float3 solar;
        if(a.survey>0) {
            // Preserve faint stars only once the sky has grown dark.
            float fading=smoothstep(-.185,-.012,a.sun.y);
#if defined(SOL_EVENT_SKY)
            fading*=1-.83*nocturne;
#endif
            background*=1-.99972*fading*(1-smoothstep(18200,71400,a.altitude));
#if defined(SOL_EVENT_SKY)
            [branch] if(SolEclipse)solar=EcDisc(ray,background);
            else
#endif
            solar=SaSurveySun(a,ray);
            if(a.planet==1) {
                float4 ice=SaTwilightIce(a,ray,distanceToScene);
                background=lerp(background,ice.rgb,ice.a);
            }
        } else solar=SaSolarDisc(mu,a.planet);
        background+=visible*(solar+SaAurora(a,ray,distanceToScene));
    }
    // Secondary light in the dusty sky remains above the reddish direct
    // lobe. Weight by atmospheric path and day so the nightside stays dark.
    if(a.survey>0 && a.planet==1){
        float broad=smoothstep(-.12,.26,a.sun.y)*exp2(-max(0,a.altitude)*.000088);
        color+=broad*(1-transmission)*float3(.431,.198,.101)*(.71+.29*saturate(ray.y));
        color=SaMarsForward(a,color,transmission,mu,ray);
    }
    // Orbital colours already account for unresolved weather. Reduce the
    // multiple-scatter fill on near-normal orbital rays, keeping the full
    // optical depth and single-scatter silhouette of a long tangent ray.
    float orbit = smoothstep(66000.0, 710000.0, a.altitude);
    float viewCos = max(0.0, ground.y - ground.x) / (2.0 * a.radius);
    float overhead = orbit * smoothstep(0.0, 0.62, viewCos);
    color *= 1.0 - overhead * (a.planet == 0 ? 0.69 : 0.44);
    transmission = lerp(transmission, sqrt(saturate(transmission)), overhead * (a.planet == 2 ? 0.89 : 0.27));
    return max(0.0, color + transmission * background);
}

// Fast lower hemisphere environment approximation for the lake. The water
// shader performs its own reflected-ray terrain visibility and Fresnel.
float3 SolarReflectSky(SolarAir a, float3 dir)
{
    float mu = saturate(dot(a.sun, dir));
    float day = smoothstep(-0.13, 0.22, a.sun.y);
    float3 top = a.planet == 0 ? float3(0.064, 0.188, 0.45) :
                 a.planet == 1 ? float3(0.22, 0.116, 0.073) : float3(0.247, 0.105, 0.054);
    float3 haze = a.planet == 0 ? float3(0.57, 0.79, 1.01) :
                  a.planet == 1 ? float3(1.1, 0.57, 0.28) : float3(1.06, 0.56, 0.13);
    float3 sky = lerp(top, haze, exp2(-6.1 * max(0.0, dir.y)));
    float3 polar = 0.0;
    [branch] if (a.planet == 0 && a.sun.y < 0.17)
        polar = SaAurora(a, dir, 1e9) * 0.92 * (1.0 - smoothstep(0.02, 0.17, a.sun.y));
    return polar + (0.026 + 0.974 * day) * sky + a.light * (0.12 * SaPhase(mu, 0.715) +
           1.4 * exp2(-max(0.0, 1.0 - mu) * 4120.0));
}

// Horizontally advected weather systems drive both the cloud volume and its
// footprint on the valley. The density still varies along all three axes.
float3 SaDrift(SolarAir a) {
    return (a.planet==0 ? float3(13.63,-4.22,-6.15) : float3(-18.37,11.24,16.07))*a.time;
}
float2 SaWind(SolarAir a)
{
    if(a.survey>0){
        float3 flow=SaDrift(a);
        return float2(dot(flow,a.east),dot(flow,a.north));
    }
    return (a.planet == 0 ? float2(13.5, 4.8) :
            a.planet == 1 ? float2(-25.0, 11.2) : float2(31.0, -8.7)) * a.time;
}
// Weather stays in the same geocentric frame at a tangent chart handoff,
// across the date line and at both poles. Cell spacing is in kilometres.
float3 SaWeatherPoint(SolarAir a,float3 p) {
    return a.radial*(a.radius+p.y)+(a.east*p.x+a.north*p.z-SaDrift(a));
}

float SaWeather(SolarAir a, float2 xz)
{
    float result = 0;
    [branch] if(a.survey>0){
        float3 q=SaWeatherPoint(a,float3(xz.x,-dot(xz,xz)*.5/a.radius,xz.y))*.000078;
        float field=.59*SaNoise3(q)+.41*SaNoise3(q*.231+3.71);
        result = saturate(1.18*field-.192+(a.weather==2?.27:0));
    }else{
        float2 p = xz - SaWind(a);
        float2 q = p * 0.000078 + float2(16.32, 3.87);
        float shape = 0.60 * SaNoise2(q) + 0.40 * SaNoise2(q * 0.24 + 3.71);
        float2 front = (p - float2(-320.0, -4720.0)) * float2(0.00027, 0.00052);
        float bank = exp2(-dot(front, front));
        float2 lee = a.planet == 0 ? float2(-3300.0, 9200.0) :
                     a.planet == 1 ? float2(3260.0, 6770.0) : float2(-4570.0, 9310.0);
        float2 delta = (p - lee) * float2(0.000306, 0.00013);
        float clear = exp2(-dot(delta, delta));
        result = saturate(-0.06 + 1.02 * shape + 0.22 * bank - 0.68 * clear);
    }
    return result;
}

float3 SaCloudPoint(SolarAir a, float3 p)
{
    float3 result = 0;
    [branch] if(a.survey>0){
        result = SaWeatherPoint(a,p)*.000263+a.radial*(SaHeight(p,a.radius)*.000158)+float3(7.23,13.65,-4.18);
    }else{
        float2 wind = SaWind(a);
        float3 q = float3(p.x - wind.x, p.y, p.z - wind.y);
        float2 horizontal = float2(0.79 * q.x - 0.61 * q.z, 0.61 * q.x + 0.79 * q.z);
        result = float3(horizontal.x, p.y, horizontal.y) * float3(0.000282, 0.000456, 0.000314)
             + float3(7.23, 13.65, -4.18);
    }
    return result;
}

float SaCloudBase(SolarAir a, float3 p, float weather)
{
    float core = SaNoise3(SaCloudPoint(a, p));
    float climate = a.planet == 0 ? -0.112 : a.planet == 1 ? -0.184 : -0.031;
    if (a.survey > 0) climate = a.planet == 0 ? -0.223 : -0.385;
    return core - 0.50 + (weather - 0.47) * 0.78 + climate;
}

float SaCloudDensity(SolarAir a, float3 p, float h, float distanceToEye, float segment)
{
    float resolution = 1.0 - smoothstep(380.0, 2850.0, segment);
    float weather = SaWeather(a, p.xz);
    float envelope = smoothstep(0.0, 0.164, h) * (1.0 - smoothstep(0.21 + 0.32 * weather, 1.0, h));
    float block = SaCloudBase(a, p, weather) - (1.0 - envelope) * 0.69;
    [branch] if (block > -0.34 && envelope > 0.0)
    {
        float3 q = SaCloudPoint(a, p);
        float3 u = q.zxy * 2.27 + float3(a.time * 0.012, 11.14, 3.63);
        float eddy = SaNoise3(u);
        block += (eddy - 0.5) * (0.23 + resolution * 0.33);
        [branch] if (a.quality > 0 && distanceToEye < 146000.0 && resolution > 0.0)
        {
            float cap = 1.0 - smoothstep(75600.0, 146000.0, distanceToEye);
            float billow = SaNoise3(q.yzx * 7.34 + 0.66 * eddy - a.time * 0.017);
            block += (0.55 - abs(2.0 * billow - 1.0)) * 0.25 * cap * resolution;
            [branch] if (a.quality > 1 && distanceToEye < 58500.0)
            {
                float erosion = SaNoise3(q * 21.76 + 0.91 * billow + a.time * 0.032);
                block += (erosion - 0.54) * resolution * 0.196 * (1.0 - smoothstep(25600.0, 58500.0, distanceToEye));
            }
        }
    }
    // Widen the density threshold if a grazing ray undersamples a cloud.
    [branch] if (a.quality > 0 && distanceToEye < 1600.0 && block > -0.125)
    {
        float3 vapor = SaCloudPoint(a, p) * 47.7 + a.time * float3(0.08, -0.21, 0.07);
        float flutter = SaNoise3(vapor);
        float tendril = SaNoise3(vapor.yzx * 2.72 + 0.61 * flutter);
        float close = 1.0 - smoothstep(245.0, 1600.0, distanceToEye);
        block += close * (0.33 * (flutter - 0.52) + 0.21 * (tendril - 0.50));
    }
    float spread = 0.112 * (1.0 - resolution);
    return smoothstep(-0.043 - spread, 0.32 + spread, block) * envelope;
}

// A light-space sample of the same weather and cloud body used by the
// integrator. The broad field filters well under motion, close to the ground.
float SolarCloudShadow(SolarAir a, float3 p)
{
    if(a.weather==1)return 1;
    float h = SaHeight(p, a.radius);
    float lightSlope = (dot(p, a.sun) + a.radius * a.sun.y) / (a.radius + h);
    float visibility = 1.0;
    [branch] if (h < 6900.0 && lightSlope > -0.025)
    {
        float along = max(0.0, 3760.0 - h) / max(0.095, lightSlope);
        float3 q = p + a.sun * along;
        float amount = smoothstep(-0.14, 0.32, SaCloudBase(a, q, SaWeather(a, q.xz)));
        float cover = a.planet == 0 ? 0.67 : a.planet == 1 ? 0.44 : 0.79;
        if (a.survey > 0) cover *= (a.planet == 0 ? 0.72 : 0.25);
        visibility -= amount * cover * (1.0 - smoothstep(3800.0, 6900.0, h))
                    * smoothstep(-0.025, 0.11, lightSlope);
    }
    return visibility;
}

float SaCloudLight(SolarAir a, float3 p, float h, float density, float slope)
{
    float3 toward = p + a.sun * 370.0;
    float nearLight = smoothstep(-0.12, 0.30, SaCloudBase(a, toward, SaWeather(a, toward.xz)));
    float shadow = 0.16 * density + 0.86 * nearLight * (1.0 - smoothstep(0.47, 0.96, h));
    [branch] if (a.quality > 1)
    {
        float3 further = p + a.sun * 1210.0;
        float farLight = smoothstep(-0.12, 0.32, SaCloudBase(a, further, SaWeather(a, further.xz)));
        shadow += 0.91 * farLight * saturate((0.91 - h) * 1.65);
    }
    float column = saturate((0.93 - h) / max(0.12, slope));
    float multiple = lerp(0.092, 0.245, h);
    return multiple + (1.0 - multiple) * exp2(-2.17 * shadow * column);
}

// The rays below the deck follow the cloud footprint through a thin layer of
// aerosol. Each quadrature sample integrates sunlight through a different gap.
float4 SaShafts(SolarAir a, float3 ray, float endDistance, float mu)
{
    float4 volume = 0.0;
    float span = min(18500.0, endDistance);
    if (a.survey > 0)
        span = min(span, max(0, 2450.0 - min(a.altitude, 2350.0)) / max(0.001, ray.y));
    [branch] if (a.altitude < 2940.0 && span > 0.1)
    {
        int steps = a.quality < 2 ? 2 : a.quality == 2 ? 6 : 10;
        float ds = span / steps;
        float total = 0.0;
        float energy = 0.0;
        float scale = a.planet == 0 ? 0.000067 : a.planet == 1 ? 0.000138 : 0.000151;
        if (a.survey > 0) scale *= (a.planet == 0 ? 0.64 : 0.19);
        [loop] for (int i = 0; i < steps; ++i)
        {
            float3 p = a.eye + ray * ((i + 0.5) * ds);
            float h = max(0.0, SaHeight(p, a.radius));
            float air = exp2(-h * 0.00114) * scale * ds;
            if (a.survey > 0) air *= 1.0 - smoothstep(1180.0, 2450.0, h);
            float shadow = SolarCloudShadow(a, p);
            // Optional host cascade lookup. p is in the shared world-space
            // tangent frame, before camera-relative subtraction. One is lit.
            #if defined(SOLAR_AIR_TERRAIN_SHADOW)
                shadow *= saturate(SOLAR_AIR_TERRAIN_SHADOW(p));
            #endif
            energy += air * shadow;
            total += air;
        }
        float phase = SaPhase(mu, 0.713);
        float visible = energy / max(0.00001, total);
        float3 fill = a.ambient * (a.planet == 0 ? 0.73 : 0.80);
        float3 directional = a.light * (0.071 + 0.32 * phase) * visible;
        float alpha = (1.0 - exp2(-1.442695 * total)) * (1.0 - smoothstep(1350.0, 2940.0, a.altitude));
        volume = float4((fill + directional) * alpha, alpha);
    }
    return volume;
}

// Returns premultiplied in-scattering and opacity. Composite with
// cloud.rgb + (1-cloud.a) * SolarAerial(...). Jitter is a fraction [0,1]
// of a sample, 0.5 for a deterministic midpoint without temporal filtering.
float4 SolarCloudLayer(SolarAir a, float3 ray, float distanceToScene, float jitter, out float2 moments)
{
    if(a.weather==1){moments=0;return 0;}
    float2 outer = SaShell(a.eye, ray, a.radius, 7200.0);
    float2 inner = SaShell(a.eye, ray, a.radius, 1600.0);
    float2 ground = SaShell(a.eye, ray, a.radius, 0.0);
    float surface = ground.y > ground.x && ground.x > 0.0 ? ground.x : 1e9;
    float limit = min(surface, distanceToScene);
    float t0 = max(0.0, outer.x);
    float t1 = outer.y;
    if (a.altitude < 1600.0) t0 = max(t0, inner.y);
    else if (inner.y > inner.x && inner.x > 0.0)
    {
        // At a tangency a pair of roots appears at a finite distance. Keep
        // the full integration span until the under-deck chord is deep enough
        // to justify discarding its far side. Density is already zero below.
        float chord = inner.y - inner.x;
        float depth = chord * chord / (8.0 * (a.radius + 1600.0));
        float cut = a.survey > 0 ? smoothstep(60.0, 365.0, depth) : 1.0;
        t1 = lerp(t1, min(t1, inner.x), cut);
    }

    float mu = clamp(dot(ray, a.sun), -1.0, 1.0);
    // A binary inner-shell hit made a bright horizontal band appear when
    // flying above the deck. Weight the air at each tap instead of enabling
    // an entire kilometre-scale column the instant the ray touches the shell.
    float shaftLimit = a.survey > 0 ? limit : min(limit, max(0.0, inner.y));
    float4 shafts = SaShafts(a, ray, shaftLimit, mu);
    float4 layer = 0.0;
    // Accumulate the inverse range weighted by the light reaching the lens.
    // The second moment channel holds coverage, excluding sun shafts.
    // Normalizing after upsampling keeps the clear-sky limit well defined.
    moments = 0.0;
    [branch] if (min(t1, limit) > t0 && a.altitude < 660000.0)
    {
        float orbital = 0.80 * smoothstep(25900.0, 162000.0, a.altitude)
                      + 0.20 * smoothstep(165000.0, 660000.0, a.altitude);
        float span = lerp(min(t1 - t0, 42100.0), t1 - t0, smoothstep(9000.0, 64000.0, a.altitude));
        float steps = a.quality == 0 ? 7 : a.quality == 1 ? 11 : a.quality == 2 ? 16 : 23;
        if (a.quality >= 2)
            steps += (a.quality == 2 ? 5.0 : 9.0) * (1.0 - smoothstep(8600.0, 24500.0, a.altitude));
        if(a.survey>0 && a.quality>=2){
            float wide=smoothstep(12700,37700,span);
            steps+=(3+6.5*wide)*(1.0-smoothstep(10000,30000,a.altitude));
        }
        int budget = (int)ceil(steps);
        float nearWeight = 1.0 - smoothstep(600.0, 5700.0, t0);
        nearWeight *= 0.46 + 0.51 * smoothstep(6800.0, 25500.0, span);
        float inv = rcp(steps);
        float previous = t0;
        // The broadest grazing steps travel kilometres. Their spatial
        // jitter must shrink as the step grows beyond local cloud detail.
        float scatter = a.survey>0 ? lerp(.37,.115,smoothstep(230,1440,span*inv)) : .39;
        float variation = scatter * (saturate(jitter) - 0.50);
        float extinction = a.planet == 0 ? 0.00126 : a.planet == 1 ? 0.00093 : 0.00165;
        if (a.survey > 0) extinction *= a.planet == 0 ? (a.weather==2?.64:.43) : (a.weather==2?.15:.046);
        float forward = 0.68 * SaPhase(mu, 0.61) + 0.32 * SaPhase(mu, 0.84);
        float backward = SaPhase(mu, -0.27);
        float phase = 0.171 + forward * 0.177 + 0.15 * backward;
        float3 tint = a.planet == 0 ? float3(1.0, 1.0, 1.0) :
                      a.planet == 1 ? float3(1.0, 0.73, 0.54) : float3(1.0, 0.565, 0.226);
        [loop] for (int j = 0; j < budget; ++j)
        {
            // March the complete shell, clipping only the final partial step
            // to depth. Changing foreground geometry cannot move earlier taps.
            float u = min(1.0, (j + 1.0) * inv);
            float next = t0 + span * lerp(u, u * u, nearWeight);
            float ds = min(next, limit) - previous;
            if (ds <= 0.0) break;
            float tap = 0.50 + ((j & 1) == 0 ? variation : -variation);
            float t = previous + ds * tap;
            previous = next;
            float3 p = a.eye + ray * t;
            float height = SaHeight(p, a.radius);
            float h = saturate((height - 1600.0) / 5600.0);
            float density = SaCloudDensity(a, p, h, t, ds);
            [branch] if (density > 0.003)
            {
                float slope = (dot(p, a.sun) + a.radius * a.sun.y) / (a.radius + height);
                float lit = smoothstep(-0.085, 0.10, slope);
                float shading = SaCloudLight(a, p, h, density, slope);
                float powder = 1.0 - exp2(-2.6 * density);
                float3 ambient = a.ambient * (0.22 + 0.52 * h + 0.105 * powder);
                float3 direct = a.light * phase * shading * (1.0 + 0.83 * powder) * lit;
                float edge = 1.0 - smoothstep(0.18, 0.75, density);
                float exposed = smoothstep(0.32, 0.87, h);
                float3 silver = a.light * (0.022 + 0.106 * exposed) * edge * shading * lit;
                float3 source = tint * (ambient + direct + silver);
                float alpha = 1.0 - exp2(-1.442695 * density * extinction * ds);
                float contribution = (1.0 - layer.a) * alpha;
                moments += contribution * float2(4096.0 / max(t, 92.0), 1.0);
                layer += contribution * float4(source, 1.0);
            }
            if (layer.a > 0.993) break;
        }
        // Keep the blue orbital limb in front of distant cloud banks and
        // hand large-scale cloud cover back to the host planet material.
        float haze = 1.0 - exp2(-0.000026 * t0);
        float low = 1.0 - smoothstep(32000.0, 175000.0, a.altitude);
        layer.rgb = lerp(layer.rgb, a.ambient * layer.a, haze * 0.46 * low);
        // Long, shallow intervals become sub-pixel sheets near the horizon.
        // Attenuate them into the clear-air solution at increasing distance.
        float grazing = smoothstep(19500.0, 82500.0, t0 + span * 0.40);
        float distant = 1.0 - 0.86 * grazing * smoothstep(14000.0, 40500.0, span);
        layer *= (1.0 - orbital) * distant;
        moments *= (1.0 - orbital) * distant * (1.0 - shafts.a);
    }
    return shafts + (1.0 - shafts.a) * layer;
}

float4 SolarCloudLayer(SolarAir a, float3 ray, float distanceToScene, float jitter)
{
    float2 unused;
    return SolarCloudLayer(a, ray, distanceToScene, jitter, unused);
}

#endif
