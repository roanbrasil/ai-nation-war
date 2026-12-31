shader_type spatial;
uniform sampler2D dirt_a : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D dirt_n : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D dirt_h : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D asf_a : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D asf_n : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D asf_h : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D noise_t : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D mask : filter_linear, repeat_disable; uniform vec2 map_size;   // R estrada, G chão de mata, B queimado
uniform sampler2D margem : filter_linear, repeat_disable; uniform vec3 solo=vec3(1.0); uniform vec3 mato_a : source_color; uniform vec3 mato_b : source_color; uniform float mato=0.0; uniform vec3 praia : source_color; uniform float frio=0.0; uniform vec3 via : source_color=vec3(0.1,0.72,1.0);
varying vec3 wp;
void vertex(){ wp=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; }
void fragment(){
	vec2 u=wp.xz; vec2 mu=u/map_size; vec3 k=all(greaterThan(mu,vec2(0.0)))&&all(lessThan(mu,vec2(1.0)))?texture(mask,mu).rgb:vec3(0.0);
	vec4 big=texture(noise_t,u*0.011), mid=texture(noise_t,u*0.07);
	vec2 r=mat2(vec2(0.8,0.6),vec2(-0.6,0.8))*u; float bl=smoothstep(0.35,0.65,big.r);
	vec3 a=mix(texture(dirt_a,u*0.13).rgb,texture(dirt_a,r*0.21).rgb,bl); vec3 h=mix(texture(dirt_h,u*0.13).rgb,texture(dirt_h,r*0.21).rgb,bl); vec2 n=mix(texture(dirt_n,u*0.13).xy,texture(dirt_n,r*0.21).xy,bl)*2.0-1.0;
	a*=mix(vec3(0.62,0.60,0.60),vec3(1.22,1.1,0.98),big.r*0.65+mid.r*0.35); float rg=0.95-0.12*h.g;
	a=mix(vec3(dot(a,vec3(0.3,0.59,0.11))),a,0.62)*0.80*solo; vec4 fino=vec4(texture(dirt_h,r*0.31).rrr*0.6+mid.g*0.4,1.0), fino2=vec4(texture(dirt_h,u*0.77).ggg,1.0); float sh=(all(greaterThan(mu,vec2(0.0)))&&all(lessThan(mu,vec2(1.0))))?texture(margem,mu).g:0.0; // g: 1 perto da água
	float gm=mato*smoothstep(0.17,0.40,big.g*0.55+mid.g*0.35+fino.r*0.22+sh*0.10-k.b*0.4)*(1.0-smoothstep(0.62,0.85,sh)); vec4 mac=texture(noise_t,r*0.0037+0.17), md2=texture(noise_t,r*0.029); // três escalas giradas: o desenho não se repete na tela
	vec3 gc=mix(mato_a,mato_b,smoothstep(0.32,0.68,mac.r*0.45+big.g*0.35+md2.r*0.2)); gc=mix(gc,mato_b*vec3(1.55,1.18,0.72),0.62*smoothstep(0.50,0.66,mac.g*0.55+md2.g*0.45)); gc*=mix(1.0,0.66,smoothstep(0.50,0.66,mac.b*0.4+big.r*0.6)); gc*=0.62+0.42*fino.g+0.34*fino2.r; a=mix(a,gc,gm); rg=mix(rg,0.92,gm); n=mix(n,(vec2(fino.r,fino.g)-0.5)*1.5,gm*0.7);
	float pr=smoothstep(0.58,0.86,sh+(mid.r-0.5)*0.25); a=mix(a,praia*(0.75+0.45*fino.g),pr); n*=1.0-pr*0.6; float ne=frio*smoothstep(0.42,0.58,big.r*0.6+mid.r*0.4); a=mix(a,vec3(0.72,0.78,0.85)*(0.8+0.25*fino.g),ne); rg=mix(rg,0.45,ne);
	float bd=(k.r-0.5)*1.6, aw=max(fwidth(bd),0.02); float road=smoothstep(-aw,aw,bd); /* bd: metros para dentro da borda da placa */ float mata=smoothstep(0.25,0.75,k.g+(mid.r-0.5)*0.6)*(1.0-frio); a=mix(a,solo*vec3(0.105,0.078,0.043)*(0.55+0.6*fino.g+0.5*fino2.r),mata*0.8); rg=mix(rg,0.95,mata);
	vec3 ah=texture(asf_h,u*0.12).rgb; const vec2 hs=vec2(1.0,1.7320508); vec2 hu=u/2.4, h1=mod(hu,hs)-hs*0.5, h2=mod(hu-hs*0.5,hs)-hs*0.5, hv=dot(h1,h1)<dot(h2,h2)?h1:h2, hc=hu-hv; // placas hexagonais de 2,4 m
	float hd=(0.5-max(dot(abs(hv),vec2(0.5,0.8660254)),abs(hv.x)))*2.4, hw=max(fwidth(u.x)+fwidth(u.y),0.015), ph=fract(sin(dot(floor(hc*2.0+0.5),vec2(12.9898,78.233)))*43758.5453);
	float junta=1.0-smoothstep(0.035,0.035+hw,hd), acesa=step(0.93,ph)*smoothstep(0.16-hw,0.16,hd)*(1.0-smoothstep(0.22,0.22+hw,hd));
	vec3 aa=mix(vec3(0.030,0.041,0.056),vec3(0.047,0.061,0.079),ph)*(0.85+0.30*fino.g); aa=mix(aa,vec3(0.007,0.010,0.014),junta); vec2 an=vec2(0.0);
	float filete=smoothstep(0.20-aw,0.20+aw,bd)*(1.0-smoothstep(0.32-aw,0.32+aw,bd)), rebordo=smoothstep(-aw,aw,bd)*(1.0-smoothstep(0.55-aw,0.55+aw,bd)); aa=mix(aa,vec3(0.015,0.020,0.027),rebordo); aa*=1.0-filete;
	a=mix(a,mix(aa,a,0.07*mid.g*(1.0-filete)),road); n=mix(n,an,road); rg=mix(rg,mix(0.34,0.5,ph),road);
	float low=1.0-mix(h.r,ah.r*0.55+0.25*ah.g,road); float wet=smoothstep(0.655,0.70,textureLod(noise_t,u*0.019+0.31,4.5).r+(low-0.5)*0.10+road*0.02)*(1.0-mata)*(1.0-gm);
	a*=mix(1.0,0.42,wet); rg=mix(rg,0.17,wet*wet); n*=1.0-wet*0.92;
	float b=smoothstep(0.1,0.9,k.b+(mid.r-0.5)*0.6*k.b); a*=1.0-0.82*b*(1.0-0.8*road); EMISSION=via*road*(filete+acesa*0.45)*(0.85+0.8*pow(0.5+0.5*sin((u.x+u.y)*0.22-TIME*1.6),6.0));
	ALBEDO=a; ROUGHNESS=rg; SPECULAR=0.5; vec3 wn=normalize(vec3(n.x*0.95,1.0,n.y*0.95)); NORMAL=normalize((VIEW_MATRIX*vec4(wn,0.0)).xyz);
}
