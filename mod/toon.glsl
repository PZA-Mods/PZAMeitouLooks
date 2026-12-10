// PZA's Post-FX for Meitou: PZA Toon on Meitou's lighting hooks (0.7.6). Author: PZA. Licence: GPLv3 or later.
// Meitou 0.24.1+ puts this file into kenshiLight, the one function every lit surface goes through (meitou.json "lighting";
// MeitouClient docs/modding.md "Lighting hooks"). The values are PARAM_s the mod sets while the game runs (ToonLive.cs): Toon switches
// and changes live, no restart. On an older Meitou the key is ignored and ToonPatch.cs rewrites the light line at the start instead.
// The maths is ToonPatch.Functions' (and ToonMath's), the same bands:
//   hookLight's light = the diffuse light (sun + sky + lamps), sun = ATMO_PI * sun * fresnelDiffuse, sky = the sky's or probes' and the lamps'.

float toonLuma(vec3 c) { return dot(c, vec3(0.2126, 0.7152, 0.0722)); }

// The banded level for a light 0 (none) .. 1 (the full sun on a facing surface): shadow, mid, lit, joined by soft steps.
float toonLevel(float t)
{
    float soft = max(PARAM_soft, 0.0005);
    float level = mix(PARAM_lv_shadow, PARAM_lv_mid, smoothstep(PARAM_shadow_edge - soft, PARAM_shadow_edge + soft, t));
    return mix(level, PARAM_lv_lit, smoothstep(PARAM_high_edge - soft, PARAM_high_edge + soft, t));
}

vec3 hookLight(vec3 light, vec3 sun, vec3 sky, vec3 n, vec3 v)
{
    float strength = clamp(PARAM_strength, 0.0, 1.0);
    if (strength <= 0.0) return light;
    float soft = max(PARAM_soft, 0.0005);
    vec3 full = sun + sky;
    float lref = PARAM_auto > 0.5 ? max(toonLuma(full), 1e-4) : max(PARAM_lightref, 1e-4);
    float l = toonLuma(light);
    float t = clamp(l / lref, 0.0, 1.5);
    float level = toonLevel(t) / max(PARAM_lv_lit, 1e-3);   // the lit band = the full light
    vec3 hue = l > 1e-6 ? light / l : vec3(1.0);
    vec3 banded = hue * level * lref;
    float shade = 1.0 - smoothstep(PARAM_shadow_edge - soft, PARAM_shadow_edge + soft, t);
    banded *= mix(vec3(1.0), vec3(PARAM_tint_r, PARAM_tint_g, PARAM_tint_b), clamp(shade * PARAM_tint_amount, 0.0, 1.0));
    float rim = pow(1.0 - clamp(dot(n, v), 0.0, 1.0), 3.0) * PARAM_rim;
    banded += vec3(PARAM_rim_r, PARAM_rim_g, PARAM_rim_b) * rim * lref * (0.35 + 0.65 * (1.0 - shade));
    return mix(light, max(banded, vec3(0.0)), strength);
}

vec3 hookAlbedo(vec3 albedo)
{
    float strength = clamp(PARAM_strength, 0.0, 1.0);
    vec3 s = mix(vec3(toonLuma(albedo)), albedo, max(PARAM_saturation, 0.0));
    return mix(albedo, max(s, vec3(0.0)), strength);
}
