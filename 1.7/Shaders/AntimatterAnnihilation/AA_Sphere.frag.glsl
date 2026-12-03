#version 450

// Swirling energy sphere (port of Unlit/SphereShader).
layout(location = 0) in vec4 vColor;
layout(location = 1) in vec2 vUv;

layout(location = 0) out vec4 outColor;

layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _EdgeColor;    // @color @default = vec4(1.0, 0.0, 0.0, 1.0)
    vec4 _FillColor;    // @color @default = vec4(1.0, 1.0, 0.0, 1.0)
    vec4 _SolidColor;   // @color @default = vec4(1.0, 0.0, 1.0, 1.0)
    float _Transparent; // @default = 1.0
    float _Luminosity;  // @default = 1.0
    float _Stretch;     // @default = 1.0
    float _LengthSpeed; // @default = 1.0
    float _RotSpeed;    // @default = 1.0
    float _GameSeconds; // global, set by TickManager
} u;

layout(set = 2, binding = 1) uniform sampler2D _MainTex;

void main()
{
    // Unity's _Time.x is seconds / 20.
    float t = u._GameSeconds;
    float tx = t / 20.0;

    vec2 uv = vUv * vec2(0.2, u._Stretch * 0.5) + vec2(fract(tx * u._RotSpeed), fract(tx * u._LengthSpeed));
    uv += vec2(sin(tx + uv.y * 40.0) * 0.05, cos(t + uv.x * 30.0) * 0.05);

    vec4 col = texture(_MainTex, uv);
    float alpha = col.b * col.b * col.b * 2.0;
    col *= u._Luminosity;
    if (u._Transparent > 0.0)
        col.a = alpha;
    else
        col = u._SolidColor;

    if (alpha > 0.3 && alpha < 0.35)
        col = u._EdgeColor;
    else if (alpha > 0.35)
        col = u._FillColor;

    outColor = col;
}
