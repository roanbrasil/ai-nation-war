shader_type fog;
// Bruma rasteira em manchas: é nela que os raios de sol aparecem entre prédios e árvores.
uniform sampler2D noise_t : filter_linear_mipmap, repeat_enable; uniform vec3 cor : source_color; uniform float forca=0.01;
void fog(){ vec3 p=WORLD_POSITION; float n=textureLod(noise_t,p.xz*0.008+TIME*0.0015,2.0).r*0.6+textureLod(noise_t,p.xz*0.021-TIME*0.002,2.0).g*0.4; DENSITY=forca*exp(-max(p.y,0.0)*0.22)*smoothstep(0.25,0.75,n); ALBEDO=cor; }
