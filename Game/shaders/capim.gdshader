shader_type spatial;
render_mode cull_disabled, shadows_disabled;
uniform vec3 a : source_color; uniform vec3 b : source_color; uniform sampler2D noise_t : filter_linear_mipmap, repeat_enable;
varying float h; varying vec3 c;
void vertex(){ h=UV.y; vec3 w=(MODEL_MATRIX*vec4(0.0,0.0,0.0,1.0)).xyz; float n=textureLod(noise_t,w.xz*0.02,1.0).r; c=mix(a,b,smoothstep(0.3,0.7,n*0.7+INSTANCE_CUSTOM.r*0.4)); float s=sin(TIME*1.6+w.x*0.35+w.z*0.22)*0.09+sin(TIME*3.1+w.x)*0.03; VERTEX.xz+=s*h*h*vec2(1.0,0.6); NORMAL=normalize(vec3(NORMAL.x*0.3,1.0,NORMAL.z*0.3)); }
void fragment(){ ALBEDO=c*(0.55+1.15*h); ROUGHNESS=0.85; SPECULAR=0.2; BACKLIGHT=c*0.35; if(!FRONT_FACING) NORMAL=-NORMAL; }
