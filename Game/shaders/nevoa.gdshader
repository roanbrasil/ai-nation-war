shader_type spatial; render_mode unshaded, depth_test_disabled, depth_draw_never, shadows_disabled, fog_disabled, cull_disabled;
uniform sampler2D prof : hint_depth_texture, filter_nearest, repeat_disable; uniform sampler2D visao : filter_linear, repeat_disable; uniform sampler2D noise_t : filter_linear_mipmap, repeat_enable; uniform vec2 map_size;
void vertex(){ POSITION=vec4(VERTEX.xy*2.0,1.0,1.0); }
void fragment(){
	float z=texture(prof,SCREEN_UV).r; vec4 v=INV_PROJECTION_MATRIX*vec4(SCREEN_UV*2.0-1.0,z,1.0); v/=v.w; vec3 w=(INV_VIEW_MATRIX*v).xyz; if(z<=0.0) w=CAMERA_POSITION_WORLD+(INV_VIEW_MATRIX*vec4(normalize(v.xyz),0.0)).xyz*900.0;
	vec2 m=w.xz/map_size; float s=texture(visao,clamp(m,vec2(0.004),vec2(0.996))).r; vec2 o=max(max(-m,m-1.0),vec2(0.0)); float fora=smoothstep(0.0,0.13,max(o.x,o.y));
	float n=texture(noise_t,w.xz*0.010+TIME*0.004).r*0.6+texture(noise_t,w.xz*0.031-TIME*0.006).g*0.4; float nunca=1.0-smoothstep(0.12,0.42,s+(n-0.5)*0.12), velho=1.0-smoothstep(0.55,0.95,s);
	float a=max(nunca*0.985,velho*0.50); a=max(a,fora*0.93); ALBEDO=mix(vec3(0.012,0.016,0.024),vec3(0.05,0.06,0.075),n*nunca*0.9); ALPHA=a;
}
