shader_type spatial;
uniform sampler2D dirt_a : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D dirt_n : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D dirt_h : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D asf_a : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D asf_n : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D asf_h : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D conc_n : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D conc_m : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D noise_t : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D mask : filter_linear, repeat_disable; uniform vec2 map_size;   // R estrada, G laje, B queimado
uniform sampler2D margem : filter_linear, repeat_disable; uniform vec3 solo=vec3(1.0); uniform vec3 mato_a : source_color; uniform vec3 mato_b : source_color; uniform float mato=0.0; uniform vec3 praia : source_color; uniform float frio=0.0;
varying vec3 wp;
void vertex(){ wp=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; }
void fragment(){
	vec2 u=wp.xz; vec2 mu=u/map_size; vec3 k=all(greaterThan(mu,vec2(0.0)))&&all(lessThan(mu,vec2(1.0)))?texture(mask,mu).rgb:vec3(0.0);
	vec4 big=texture(noise_t,u*0.011), mid=texture(noise_t,u*0.07);
	vec2 r=mat2(vec2(0.8,0.6),vec2(-0.6,0.8))*u; float bl=smoothstep(0.35,0.65,big.r);
	vec3 a=mix(texture(dirt_a,u*0.13).rgb,texture(dirt_a,r*0.21).rgb,bl); vec3 h=mix(texture(dirt_h,u*0.13).rgb,texture(dirt_h,r*0.21).rgb,bl); vec2 n=mix(texture(dirt_n,u*0.13).xy,texture(dirt_n,r*0.21).xy,bl)*2.0-1.0;
	a*=mix(vec3(0.62,0.60,0.60),vec3(1.22,1.1,0.98),big.r*0.65+mid.r*0.35); float rg=0.95-0.12*h.g;
	a=mix(vec3(dot(a,vec3(0.3,0.59,0.11))),a,0.62)*0.80*solo; vec4 fino=vec4(texture(dirt_h,r*0.31).rrr*0.6+mid.g*0.4,1.0), fino2=vec4(texture(dirt_h,u*0.77).ggg,1.0); float sh=(all(greaterThan(mu,vec2(0.0)))&&all(lessThan(mu,vec2(1.0))))?texture(margem,mu).g:0.0; // g: 1 perto da água
	float gm=mato*smoothstep(0.17,0.40,big.g*0.55+mid.g*0.35+fino.r*0.22+sh*0.10-k.b*0.4)*(1.0-smoothstep(0.62,0.85,sh)); vec3 gc=mix(mato_a,mato_b,smoothstep(0.3,0.7,mid.r*0.6+big.g*0.4))*(0.45+0.75*fino.g+0.45*fino2.r); a=mix(a,gc,gm); rg=mix(rg,0.92,gm); n=mix(n,(vec2(fino.r,fino.g)-0.5)*1.5,gm*0.7);
	float pr=smoothstep(0.58,0.86,sh+(mid.r-0.5)*0.25); a=mix(a,praia*(0.75+0.45*fino.g),pr); n*=1.0-pr*0.6; float ne=frio*smoothstep(0.42,0.58,big.r*0.6+mid.r*0.4); a=mix(a,vec3(0.72,0.78,0.85)*(0.8+0.25*fino.g),ne); rg=mix(rg,0.45,ne);
	float road=smoothstep(0.30,0.52,k.r+(mid.r-0.5)*0.55+(h.r-0.5)*0.22); float slab=smoothstep(0.42,0.52,k.g+(mid.r-0.5)*0.5);
	vec3 aa=texture(asf_a,u*0.12).rgb*1.35; vec3 ah=texture(asf_h,u*0.12).rgb; vec2 an=texture(asf_n,u*0.12).xy*2.0-1.0;
	a=mix(a,mix(aa,a,0.30*mid.g*(1.0-ah.r)+0.05),road); n=mix(n,an,road); rg=mix(rg,0.78,road);
	vec3 cm=texture(conc_m,u*0.16).rgb; a=mix(a,vec3(0.125,0.12,0.113)*(0.6+0.6*cm.g)*cm.r,slab); n=mix(n,texture(conc_n,u*0.16).xy*2.0-1.0,slab); rg=mix(rg,0.85,slab);
	float low=1.0-mix(h.r,ah.r*0.55+0.25*ah.g,road); float wet=smoothstep(0.655,0.70,textureLod(noise_t,u*0.019+0.31,4.5).r+(low-0.5)*0.10+road*0.02)*(1.0-slab*0.7)*(1.0-gm);
	a*=mix(1.0,0.42,wet); rg=mix(rg,0.17,wet*wet); n*=1.0-wet*0.92;
	float b=smoothstep(0.1,0.9,k.b+(mid.r-0.5)*0.6*k.b); a*=1.0-0.82*b; 
	ALBEDO=a; ROUGHNESS=rg; SPECULAR=0.5; vec3 wn=normalize(vec3(n.x*0.95,1.0,n.y*0.95)); NORMAL=normalize((VIEW_MATRIX*vec4(wn,0.0)).xyz);
}
