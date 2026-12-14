// PZA's Post-FX for Meitou (0.8.0): Character cel-material pop on Meitou 0.25.0's CharacterSurface hook. Author: PZA. Licence: GPLv3 or later.
// Applied selectively to characters when Toon + Character cel pop are on (CharacterPop.cs): softens harsh realistic gloss/metallic glare
// and gently boosts character albedo saturation & brightness so characters read cleanly against painted or outlined worlds.

void hookSurface(inout vec3 albedo, inout float gloss, inout float metal, inout float alpha, vec2 uv, vec4 meshColour, vec3 bindPos)
{
    float luma = dot(albedo, vec3(0.2126, 0.7152, 0.0722));
    vec3 vivid = mix(vec3(luma), albedo, 1.18);
    albedo = clamp(vivid * 1.06, vec3(0.0), vec3(1.0));
    gloss *= 0.35;
    metal *= 0.45;
}
