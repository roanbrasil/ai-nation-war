// Material único de pessoas, robôs, veículos e navios. UV.x diz de que é feita cada face: tecido, aço, vidro, pele… (tabela em models/materiais.json)
uniform vec4 t_cor[64]; uniform vec4 t_gasto[64]; uniform vec4 t_uso[64]; uniform vec4 t_camo[64]; uniform vec4 t_extra[64];
uniform sampler2DArray band_t : source_color, filter_linear_mipmap_anisotropic, repeat_disable; uniform int id_band=-1; uniform int id_nac2=-1; uniform int id_pele=-1; uniform int id_cabelo=-1; uniform int id_pelo=-1;
uniform vec3 dust_col : source_color = vec3(0.33,0.295,0.255);
uniform sampler2D noise_t : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D nrm_t : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D mask_t : filter_linear_mipmap_anisotropic, repeat_enable;
instance uniform float burn : instance_index(0) = 0.0; instance uniform vec4 team : instance_index(1) = vec4(0.3,0.32,0.35,1.0);
instance uniform vec4 team2 : instance_index(2) = vec4(0.8,0.8,0.8,0.0); varying vec3 op; varying vec3 on; varying mat3 o2v; varying float up; varying float hy; varying flat int id;
void vertex(){ id=int(UV.x*64.0); 
#ifdef CORPO
	op=CUSTOM0.xyz; on=CUSTOM1.xyz;
#else
	op=VERTEX+vec3(COLOR.g*7.3,COLOR.g*3.1,COLOR.g*5.7); on=NORMAL;
#endif
	 o2v=mat3(normalize(MODELVIEW_MATRIX[0].xyz),normalize(MODELVIEW_MATRIX[1].xyz),normalize(MODELVIEW_MATRIX[2].xyz)); up=normalize(mat3(MODEL_MATRIX)*NORMAL).y; hy=(MODEL_MATRIX*vec4(VERTEX,1.0)).y; }
vec4 tri(sampler2D t, vec3 p, vec3 w){ return texture(t,p.zy)*w.x+texture(t,p.xz)*w.y+texture(t,p.xy)*w.z; }
void fragment(){
	vec4 cor=t_cor[id], gas=t_gasto[id], uso=t_uso[id], cam=t_camo[id], ext=t_extra[id];
	vec3 n=normalize(on); vec3 w=pow(abs(n),vec3(6.0)); w/=(w.x+w.y+w.z); vec3 p=vec3(op.x,-op.y,op.z)*uso.z;
	vec4 N=tri(noise_t,p*0.9,w); vec4 N2=tri(noise_t,p*0.31,w); vec3 m=tri(mask_t,p,w).rgb; float tec=ext.z; float ns=uso.w*(1.0-0.55*tec);
	vec3 tx=texture(nrm_t,p.zy).xyz*2.0-1.0, ty=texture(nrm_t,p.xz).xyz*2.0-1.0, tz=texture(nrm_t,p.xy).xyz*2.0-1.0; vec3 bn=n+ns*(vec3(0.0,-tx.y,tx.x)*w.x+vec3(ty.x,0.0,ty.y)*w.y+vec3(tz.x,-tz.y,0.0)*w.z)*(1.0-tec);
	vec3 nv=NORMAL;
	vec3 dob=vec3(texture(noise_t,op.zy*2.1).r-0.5,texture(noise_t,op.xz*2.1).r-0.5,texture(noise_t,op.xy*2.1).r-0.5); bn+=dob*tec*0.55; // dobras de pano
#ifdef CORPO
	if(id==id_pelo||id==id_cabelo){ vec3 q=op*vec3(95.0,95.0,16.0); bn+=(vec3(texture(noise_t,q.zy*0.11).r,texture(noise_t,q.xz*0.11).r,texture(noise_t,q.xy*0.11).g)-0.5)*1.1; }
	NORMAL=normalize(nv+o2v*(bn-n)*0.9);   // a pele já dobrada manda na forma; a textura só acrescenta relevo
	vec3 tinta=COLOR.rgb*COLOR.rgb*2.0; if(id!=id_pelo) tinta=min(tinta*1.45,vec3(1.35)); else tinta*=1.25; float var=0.5;
#else
	NORMAL=normalize(o2v*normalize(bn)); vec3 tinta=vec3(1.0); float var=COLOR.g;
#endif
	vec3 b=cor.rgb; vec4 C=tri(noise_t,(vec3(op.x,-op.y,op.z))*mix(0.22,0.75,tec),w); b=mix(b,cam.rgb,smoothstep(0.50,0.56,C.r)*cam.a); b=mix(b,cor.rgb*1.45+0.012,smoothstep(0.60,0.66,C.g)*cam.a*0.55);
	b=mix(b,team.rgb*0.80+0.010,ext.x); if(id==id_nac2) b=team2.rgb*0.80+0.010;
	if(id==id_pele) b=cor.rgb*mix(vec3(1.10,1.06,1.05),vec3(0.17,0.135,0.125),team2.a); if(id==id_cabelo) b=mix(cor.rgb*(1.0+3.5*step(team2.a,0.12)),vec3(0.008),smoothstep(0.35,0.6,team2.a));
	b*=tinta;
	float e=clamp(smoothstep(0.86-uso.x*0.42,0.93-uso.x*0.36,N.r*0.62+N.g*0.38)*0.8+N.b*0.22*uso.x,0.0,1.0)*(1.0-0.7*step(0.5,ext.x));
	vec3 c=mix(b*(0.84+0.30*N2.r+0.10*(var-0.5)),gas.rgb*(0.7+0.6*N.g),e); c*=mix(1.0,m.r,0.55*(1.0-tec)*step(0.01,uso.w));
	float grime=(1.0-smoothstep(0.0,1.3,hy))*0.55*N2.r; float d=clamp(smoothstep(0.45,0.95,up)*uso.y*0.7*smoothstep(0.35,0.95,N2.r+N.g*0.3)+grime*uso.y*1.6,0.0,0.85); c=mix(c,dust_col*(0.6+0.5*N.g),d);
	c=mix(c,vec3(0.012),burn*(0.75+0.25*N.r)); float fr=pow(1.0-clamp(dot(NORMAL,VIEW),0.0,1.0),3.0); c+=c*tec*fr*0.9;
	if(id==id_band){ vec2 f=vec2(clamp((fract(UV.x*64.0)-0.02)/0.96,0.0,1.0),1.0-UV.y); c=texture(band_t,vec3(f,team.a)).rgb*(0.75+0.25*N2.r)*min(tinta.g+0.15,1.0); c=mix(c,vec3(0.012),burn*0.9); }
	vec3 lum=ext.x>0.5?team.rgb/max(max(team.r,max(team.g,team.b)),0.05):cor.rgb; ALBEDO=c*(ext.y>0.0?0.4:1.0); EMISSION=lum*ext.y*(1.0-burn);
	METALLIC=mix(cor.a,0.0,max(d,burn)); ROUGHNESS=clamp(gas.a+(N.g-0.5)*0.22*step(0.1,gas.a)+d*0.3+burn*0.4,0.05,1.0); SPECULAR=mix(0.5,0.22,tec); AO=mix(1.0,m.r,0.5); AO_LIGHT_AFFECT=0.25;
#ifdef CORPO
	AO=clamp(tinta.g*0.9+0.2,0.0,1.0); if(id==id_pele){ ROUGHNESS=mix(0.46,0.62,N.g); }
#endif
}
