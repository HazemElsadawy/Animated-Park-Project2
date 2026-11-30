#version 330 core

layout (location = 0) in vec3 aPosition;   // vertex position
layout (location = 1) in vec3 aColor;      // vertex color

out vec3 vColor;                           // passed to the fragment shader

uniform mat4 uModel;        // object transform
uniform mat4 uView;         // camera
uniform mat4 uProjection;   // 2D orthographic projection

void main()
{
    gl_Position = uProjection * uView * uModel * vec4(aPosition, 1.0);
    vColor = aColor;
}
