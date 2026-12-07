#version 330 core

in vec2 vTexCoord;

uniform sampler2D uSceneTexture;
uniform float uTime;
uniform vec3 uMirrorTint;
uniform float uShimmerStrength;
uniform float uGlowHeight;

out vec4 FragColor;

void main()
{
    float wave = uShimmerStrength > 0.00001
        ? sin(vTexCoord.y * 42.0 + uTime * 3.5) * uShimmerStrength
        : 0.0;
    vec2 warpedUv = vec2(clamp(vTexCoord.x + wave, 0.0, 1.0), vTexCoord.y);

    vec4 baseSample = texture(uSceneTexture, warpedUv);
    vec3 tinted = mix(baseSample.rgb, baseSample.rgb * uMirrorTint, 0.35);

    // Optional edge shading along the mirror line (disabled when uGlowHeight <= 0)
    float distFromMirrorLine = 1.0 - vTexCoord.y;
    float glow = uGlowHeight > 0.001
        ? smoothstep(uGlowHeight, 0.0, distFromMirrorLine)
        : 0.0;
    vec3 glowColor = vec3(0.14, 0.16, 0.28) * glow * 0.25;

    FragColor = vec4(tinted + glowColor, baseSample.a);
}
