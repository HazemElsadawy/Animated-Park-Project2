#version 330 core

in vec3 vColor;       // interpolated between the vertices
out vec4 FragColor;

void main()
{
    FragColor = vec4(vColor, 1.0);
}
