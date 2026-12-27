shader_type spatial;
// opaca de propósito: assim a névoa da guerra, que lê a profundidade, também cobre a água
uniform vec3 raso : source_color; uniform vec3 fundo : source_color; uniform vec3 espuma : source_color; uniform float brilho=0.0; uniform sampler2D margem : filter_linear, repeat_disable; uniform sampler2D noise_t : filter_linear_mipmap_anisotropic, repeat_enable; uniform vec2 map_size; varying vec3 wp;
void vertex(){ wp=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; }
void fragment(){
	vec2 u=wp.xz; float t=TIME; float d=texture(margem,u/map_size).r; // 0 na margem, 1 no fundo
	vec4 a=texture(noise_t,u*0.045+vec2(t*0.012,t*0.007)), b=texture(noise_t,u*0.071-vec2(t*0.010,-t*0.013)), c=texture(noise_t,u*0.21+vec2(-t*0.03,t*0.02));
	vec2 n=(vec2(a.r-b.g,a.g-b.r)+0.45*vec2(c.r-0.5,c.g-0.5))*0.55; vec3 w=normalize(vec3(n.x,1.0,n.y)); NORMAL=normalize((VIEW_MATRIX*vec4(w,0.0)).xyz);
	float f=smoothstep(0.10,0.02,d+0.05*sin(t*0.9+u.x*0.35+a.r*7.0)+(c.r-0.5)*0.12); vec3 q=mix(raso,fundo,smoothstep(0.0,0.75,d));
	float veio=smoothstep(0.10,0.0,abs(a.r-b.r)); q=mix(q,espuma,f*0.45); ALBEDO=q; ROUGHNESS=mix(0.07,0.6,f); METALLIC=0.0; SPECULAR=0.6; EMISSION=brilho*(q*0.55+espuma*veio*1.6);
}
