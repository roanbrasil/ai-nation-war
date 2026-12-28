shader_type spatial; render_mode cull_disabled, world_vertex_coords;
// bandeira no mastro: o pano corre com o vento, igual para todas. UV2.y>0.5 = mastro.
uniform sampler2DArray band_t : source_color, filter_linear_mipmap_anisotropic, repeat_disable; instance uniform vec4 team : instance_index(1) = vec4(1.0,1.0,1.0,0.0); instance uniform float burn : instance_index(0) = 0.0; global uniform vec2 vento_dir; varying float dobra;
void vertex(){ if(UV2.y<0.5){ vec3 o=(MODEL_MATRIX*vec4(0.0,0.0,0.0,1.0)).xyz; float esc=length(MODEL_MATRIX[1].xyz); float u=UV.x, w=UV2.x*esc; vec3 d=normalize(vec3(vento_dir.x,0.0,vento_dir.y)); vec3 l=vec3(-d.z,0.0,d.x); float t=TIME*5.2+o.x*0.7+o.z*0.4; float h=(VERTEX.y-o.y); float a=u*w;
		float s1=sin(u*7.5-t+h*0.9), s2=sin(u*13.0-t*1.7+h*2.0+1.3); float amp=w*0.085*smoothstep(0.0,0.5,u); VERTEX=o+vec3(0.0,h,0.0)+d*a*(0.96-0.03*s1)+l*(s1*amp+s2*amp*0.35)+vec3(0.0,-w*0.13*u*u+0.02*w*s2*u,0.0);
		float dz=(cos(u*7.5-t+h*0.9)*7.5+cos(u*13.0-t*1.7+h*2.0+1.3)*4.5)*amp/w; NORMAL=normalize(l-d*dz); dobra=dz; } }
void fragment(){ if(UV2.y<0.5){ vec3 c=texture(band_t,vec3(UV,team.a)).rgb; ALBEDO=mix(c*(0.62+0.09*dobra),vec3(0.02),burn); ROUGHNESS=0.85; SPECULAR=0.2; BACKLIGHT=c*0.10; if(!FRONT_FACING) NORMAL=-NORMAL; } else { ALBEDO=vec3(0.32); METALLIC=0.8; ROUGHNESS=0.4; } }
