shader_type spatial;
// material das peças: texturas projetadas pelos três eixos, aresta gasta (COLOR.r) e poeira nas faces de cima
uniform float folha=0.0; uniform vec3 base : source_color; uniform vec3 worn : source_color; uniform float metal=0.0; uniform float metal_worn=0.8; uniform float rough=0.6; uniform float wear=0.5; uniform float dust=0.4; uniform float scale=0.4; uniform float nstr=1.0;
uniform vec3 dust_col : source_color = vec3(0.33,0.295,0.255);
uniform sampler2D noise_t : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D nrm_t : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D mask_t : filter_linear_mipmap_anisotropic, repeat_enable;
instance uniform float burn : instance_index(0) = 0.0; instance uniform vec4 team : instance_index(1) = vec4(0.3,0.32,0.35,1.0); uniform bool use_team = false;
varying vec3 op; varying vec3 on; varying mat3 o2v; varying float up; varying float hy;
void vertex(){ op=VERTEX+vec3(COLOR.g*7.3,COLOR.g*3.1,COLOR.g*5.7); on=NORMAL; o2v=mat3(normalize(MODELVIEW_MATRIX[0].xyz),normalize(MODELVIEW_MATRIX[1].xyz),normalize(MODELVIEW_MATRIX[2].xyz)); up=normalize(mat3(MODEL_MATRIX)*NORMAL).y; hy=(MODEL_MATRIX*vec4(VERTEX,1.0)).y; }
vec4 tri(sampler2D t, vec3 p, vec3 w){ return texture(t,p.zy)*w.x+texture(t,p.xz)*w.y+texture(t,p.xy)*w.z; }
void fragment(){
	vec3 n=normalize(on); vec3 w=pow(abs(n),vec3(6.0)); w/=(w.x+w.y+w.z); vec3 p=vec3(op.x,-op.y,op.z)*scale;
	vec4 N=tri(noise_t,p*0.9,w); vec4 N2=tri(noise_t,p*0.23,w); vec3 m=tri(mask_t,p,w).rgb;
	vec3 tx=texture(nrm_t,p.zy).xyz*2.0-1.0, ty=texture(nrm_t,p.xz).xyz*2.0-1.0, tz=texture(nrm_t,p.xy).xyz*2.0-1.0;
	vec3 bn=n+nstr*(vec3(0.0,-tx.y,tx.x)*w.x+vec3(ty.x,0.0,ty.y)*w.y+vec3(tz.x,-tz.y,0.0)*w.z);
	NORMAL=normalize(o2v*normalize(bn));
	float e=clamp(COLOR.r*1.25*smoothstep(0.28,0.55,N.g*0.6+N.r*0.5)+smoothstep(0.80-wear*0.34,0.87-wear*0.33,N.r*0.62+N.g*0.38)*0.85+N.b*0.35*wear,0.0,1.0);
	if(use_team) e*=0.35; vec3 bb=use_team?team.rgb*0.85+0.012:base; vec3 c=mix(bb*(0.72+0.5*N2.r+0.16*(COLOR.g-0.5)),worn*(0.7+0.6*N.g),e);
	c*=mix(1.0,m.r,0.8)*(0.82+0.3*N.a);
	float grime=(1.0-smoothstep(0.0,1.1,hy))*0.4*N2.r; float d=clamp(smoothstep(0.45,0.95,up)*dust*0.75*smoothstep(0.35,0.95,N2.r+N.g*0.3)+grime*dust*1.4,0.0,1.0);
	c=mix(c,dust_col*(0.7+0.5*N.g),d); c=mix(c,vec3(0.012),burn*(0.75+0.25*N.r));
	if(folha>0.0) BACKLIGHT=c*folha*vec3(1.25,1.15,0.55);
	ALBEDO=c; METALLIC=mix(mix(metal,metal_worn,e),0.0,max(d,burn)); ROUGHNESS=clamp(mix(rough,rough*0.8+0.05,e)+(N.g-0.5)*0.28+d*0.35+burn*0.4,0.12,1.0); SPECULAR=0.5; AO=mix(1.0,m.r,0.7); AO_LIGHT_AFFECT=0.35;
}
