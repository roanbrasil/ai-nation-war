shader_type spatial; render_mode unshaded, blend_mix, depth_draw_never, shadows_disabled, cull_disabled;
// espuma: proa em V e esteira atrás do navio
uniform sampler2D noise_t : filter_linear_mipmap, repeat_enable; instance uniform float forca : instance_index(0) = 0.0; varying vec3 wp;
void vertex(){ wp=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; }
void fragment(){ vec2 u=vec2(abs(UV.x-0.5)*2.0,UV.y); float n=texture(noise_t,wp.xz*0.16+vec2(TIME*0.05,0.0)).r*0.6+texture(noise_t,wp.xz*0.47-TIME*0.07).g*0.4;
	float br=0.16+u.y*0.62; float v=smoothstep(0.13,0.0,abs(u.x-br))*(1.0-smoothstep(0.35,0.95,u.y))*smoothstep(0.0,0.06,u.y); float t=smoothstep(0.34,0.05,u.x)*smoothstep(0.40,0.52,u.y)*(1.0-smoothstep(0.6,1.0,u.y));
	ALBEDO=vec3(0.86,0.93,0.95); ALPHA=clamp((v*0.95+t*0.8)*smoothstep(0.34,0.62,n+0.10*v)*forca,0.0,0.9); }
