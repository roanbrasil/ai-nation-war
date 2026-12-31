shader_type spatial;
instance uniform vec4 team : instance_index(1) = vec4(0.2,0.7,1.0,1.0); instance uniform float burn : instance_index(0) = 0.0;
void fragment(){ float mx=max(team.r,max(team.g,team.b)); vec3 c=mix(team.rgb/max(mx,0.05),vec3(1.0),0.12); ALBEDO=c*0.3; ROUGHNESS=0.4; EMISSION=c*2.0*(1.0-burn); }
