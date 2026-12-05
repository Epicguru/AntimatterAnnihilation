#version 450

// Pulsing radial falloff (port of Unlit/FalloffShader).
layout(location = 0) in vec4 vColor;
layout(location = 1) in vec2 vUv;

layout(location = 0) out vec4 outColor;

layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _ColorA;       // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
    vec4 _ColorB;       // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
    float _GameSeconds; // global, set by TickManager
} u;

void main()
{
    float t = min(length(vec2(0.5, 0.5) - vUv) * 2.0, 1.0);

    float s = 1.0 - sin(t * 8.0 - u._GameSeconds * 36.0);
    s = max(s * s * s, 0.0);
    t = min(t + s * 0.15 * (1.0 - t), 1.0);

    outColor = mix(u._ColorA, u._ColorB, t);
}
