shader_type sky;
// Céu HDR: degradê do planeta, sol e halo muito acima de 1,0 e nuvens de ruído com a borda acesa. Sem TIME de propósito: o mapa de reflexos só é calculado uma vez.
uniform vec3 topo : source_color; uniform vec3 horizonte : source_color; uniform sampler2D noise_t : filter_linear_mipmap, repeat_enable; uniform float nuvens=0.5;
float fbm(vec2 u){ return textureLod(noise_t,u*0.5,4.0).r*0.58+textureLod(noise_t,u*1.3+0.37,3.5).g*0.27+textureLod(noise_t,u*3.1-0.21,3.0).r*0.15; }
void sky(){
	vec3 d=EYEDIR, s=LIGHT0_ENABLED?LIGHT0_DIRECTION:vec3(0.0,1.0,0.0), luz=LIGHT0_ENABLED?LIGHT0_COLOR*LIGHT0_ENERGY:vec3(0.0); float m=max(dot(d,s),0.0);
	vec3 c=d.y>0.0?mix(horizonte,topo,pow(d.y,0.42)):mix(horizonte*0.55,horizonte*0.2,pow(-d.y,0.4));
	c+=luz*(pow(m,48.0)*0.10+pow(m,7.0)*0.035); if(!AT_CUBEMAP_PASS) c+=luz*smoothstep(0.99985,0.99996,m)*40.0;
	if(d.y>0.01){ vec2 u=d.xz/(d.y+0.16)*0.075; float n=fbm(u), n2=fbm(u+s.xz*0.012); float a=smoothstep(0.60-nuvens*0.22,0.76-nuvens*0.16,n)*smoothstep(0.01,0.16,d.y);
		vec3 q=mix(horizonte*0.62,horizonte+luz*0.16,clamp(0.55+(n-n2)*5.0,0.0,1.0))+luz*pow(m,10.0)*0.22*(1.0-a); c=mix(c,q,a*0.9); }
	COLOR=c;
}
