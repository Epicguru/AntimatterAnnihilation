#version 450

// Rippling sky beam (port of Unlit/SkBeamShader fragment stage). Same as AA_Beam.
layout(location = 0) in vec4 vColor;
layout(location = 1) in vec2 vUv;

layout(location = 0) out vec4 outColor;

layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _Color;          // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
    vec4 _TexTiling;      // @default = vec4(1.0, 1.0, 0.0, 0.0)
    float _HorizontalSpeed; // @default = 1.0
    float _VerticalSpeed;   // @default = 1.0
    float _MinAlpha;        // @default = 0.3
    float _GameSeconds;     // global, set by TickManager
} u;

layout(set = 2, binding = 1) uniform sampler2D _MainTex;

void main()
{
    float t = u._GameSeconds;
    vec2 uv = vUv * u._TexTiling.xy + u._TexTiling.zw + vec2(fract(t * u._HorizontalSpeed), -fract(t * u._VerticalSpeed));
    vec4 col = texture(_MainTex, uv) * u._Color;
    col.a = max(col.a, u._MinAlpha);
    outColor = col;
}
