shader_type spatial; render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never;
uniform vec3 cor : source_color = vec3(0.2,0.9,1.0); uniform float largura=0.09; instance uniform float alfa=1.0;
void fragment(){ float r=length(UV-0.5)*2.0; float a=smoothstep(1.0,0.96,r)*smoothstep(1.0-largura*2.0,1.0-largura,r); ALBEDO=cor*1.6; ALPHA=(a+0.10*step(r,1.0)*r*r)*alfa; }
