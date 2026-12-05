#version 450

// Rippling sky beam (port of Unlit/SkBeamShader vertex stage). Expects a cylinder mesh along +Z.
layout(location = 0) in vec3 inPosition; // @vertex Position required
layout(location = 2) in vec4 inColor; // @vertex Color optional @default = vec4(1.0, 1.0, 1.0, 1.0)
layout(location = 3) in vec4 inUv0; // @vertex TexCoord0 optional @default = vec4(0.0, 0.0, 0.0, 0.0)

layout(push_constant) uniform Push { mat4 modelMatrix; } push;

layout(location = 0) out vec4 vColor;
layout(location = 1) out vec2 vUv;

layout(set = 0, binding = 0) uniform VertexUniforms
{
    mat4 ViewProj;
} uVertex;

// Must match the block in AA_SkyBeam.frag.glsl: the material layout is parsed from the fragment shader.
layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _Color;
    vec4 _TexTiling;
    float _HorizontalSpeed;
    float _VerticalSpeed;
    float _MinAlpha;
    float _GameSeconds;
} u;

void main()
{
    vec3 pos = inPosition;
    float ripple = sin(pos.z * 60.0 - u._GameSeconds * 30.0);
    pos.xy += pos.xy * (1.0 + ripple * 1.2) * 0.8;

    gl_Position = uVertex.ViewProj * push.modelMatrix * vec4(pos, 1.0);
    vColor = inColor;
    vUv = inUv0.xy;
}
