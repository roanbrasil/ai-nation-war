# Escultura por campo de distância: formas suaves que se fundem (músculo, pele, pano), viram malha única, leve e presa a um esqueleto.
# Grava NOME.corpo: malha + ossos. Coordenadas do Blender (frente -Y, Z para cima); a gravação converte para o Godot.
import numpy as np, openvdb, struct
from mathutils import noise as _mn
F32=np.float32
def _inv(M): return np.array(M.inverted(),F32)
def _loc(M,p): I=_inv(M); return p@I[:3,:3].T+I[:3,3]
def _suave(x): x=np.clip(x,0,1); return x*x*(3-2*x)
class Barro:
    def __init__(s,ossos): s.F=[]; s.o=ossos       # ossos: nome -> matriz de repouso
    def _add(s,f,caixa,mat,osso,k,op,tinta): s.F.append(dict(f=f,c=caixa,m=mat,o=osso,k=k,op=op,t=tinta)); return s
    def bola(s,c,r,mat,osso,k=.02,rot=(0,0,0),op='+',tinta=None,M=Matrix()):
        r=np.array(r if isinstance(r,(tuple,list)) else (r,)*3,F32); T=M@_T(c,rot)
        def f(p): q=_loc(T,p); a=np.linalg.norm(q/r,axis=1); b=np.linalg.norm(q/(r*r),axis=1); return np.where(b<1e-6,-r.min(),a*(a-1)/np.maximum(b,1e-6))
        c=np.array(T.translation); return s._add(f,(c-r.max(),c+r.max()),mat,osso,k,op,tinta)
    def osso(s,a,b,ra,rb,mat,osso,k=.02,op='+',tinta=None,M=Matrix()):
        a,b=np.array(M@Vector(a),F32),np.array(M@Vector(b),F32); d=b-a; L=max(1e-9,float(d@d))
        def f(p): t=np.clip((p-a)@d/L,0,1); return np.linalg.norm(p-a-t[:,None]*d,axis=1)-(ra+(rb-ra)*t)
        r=max(ra,rb); return s._add(f,(np.minimum(a,b)-r,np.maximum(a,b)+r),mat,osso,k,op,tinta)
    def linha(s,pts,rs,mat,osso,k=.02,**w): [s.osso(pts[i],pts[i+1],rs[i],rs[i+1],mat,osso,k,**w) for i in range(len(pts)-1)]; return s
    def tubo(s,M,S,mat,osso,k=.03,dobras=(),op='+',tinta=None,fase=0.):
        """Seções (centro, a, b, expoente) ao longo de z local; dobras de pano: (z, largura, altura, passo)."""
        Q=[]
        for q in S: b=q[2] if isinstance(q[2],tuple) else (q[2],q[2]); Q.append((q[0][2],q[0][0],q[0][1],q[1],b[0],b[1],q[3] if len(q)>3 else 2))
        K=[]; m=len(Q)
        for i in range(m-1): w=[Q[max(0,i-1)],Q[i],Q[i+1],Q[min(m-1,i+2)]]; K+=[[_cat(*[v[j] for v in w],t/6) for j in range(7)] for t in range(6)]
        K=np.array(K+[Q[-1]],F32); K=K[np.argsort(K[:,0],kind='stable')]; z0,z1=K[0,0],K[-1,0]
        def f(p):
            q=_loc(M,p); z=np.clip(q[:,2],z0,z1); I=[np.interp(z,K[:,0],K[:,j]) for j in range(1,7)]; x,y=q[:,0]-I[0],q[:,1]-I[1]; a=np.maximum(I[2],.002); b=np.maximum(np.where(y>0,I[3],I[4]),.002); e=np.maximum(I[5],1.3)
            g=((np.abs(x)/a)**e+(np.abs(y)/b)**e)**(1/e); r=np.hypot(x,y); d=np.where(g<.15,-np.minimum(a,b),r*(1-1/np.maximum(g,.15))); dz=q[:,2]-z; d=np.where(dz==0,d,np.hypot(np.maximum(d,0),dz))
            if dobras:
                th=np.arctan2(x,y)
                for zc,w,am,la in dobras: u=np.pi*(q[:,2]/la+.55*np.sin(th+fase+zc*9)+.30*np.sin(2*th+fase*2.3)+.18*np.sin(q[:,2]*31+fase)); d=d-am*np.exp(-((q[:,2]-zc)/w)**2)*(np.abs(np.sin(u))**.7-.55)
            return d
        L=[Vector(v) for v in ((x,y,z) for x in(-1,1) for y in(-1,1) for z in(z0,z1))]; R=float(max(K[:,3].max(),K[:,4].max(),K[:,5].max())+max(np.abs(K[:,1]).max(),np.abs(K[:,2]).max())); P_=np.array([M@Vector((v.x*R,v.y*R,v.z)) for v in L]); return s._add(f,(P_.min(0),P_.max(0)),mat,osso,k,op,tinta)
    def campo(s,p):
        """Distância final, forma mais próxima e distância por osso."""
        d=np.full(len(p),.12,F32); viz=np.full(len(p),.12,F32); quem=np.zeros(len(p),np.int32); bo={}
        for i,g in enumerate(s.F):
            mg=max(.03,2*g['k']); ix=np.nonzero(np.all((p>g['c'][0]-mg)&(p<g['c'][1]+mg),axis=1))[0]
            if not len(ix): continue
            v=g['f'](p[ix]).astype(F32); k=max(g['k'],1e-5); a=d[ix]
            if g['op']=='+':
                h=np.maximum(k-np.abs(a-v),0)/k; d[ix]=np.minimum(a,v)-h*h*k/4; q=v<viz[ix]; viz[ix[q]]=v[q]; quem[ix[q]]=i
                B=bo.setdefault(g['o'],np.full(len(p),.12,F32)); B[ix]=np.minimum(B[ix],v)
            else: h=np.maximum(k-np.abs(a+v),0)/k; d[ix]=np.maximum(a,-v)+h*h*k/4
        return d,quem,bo
    def malha(s,h,alvo):
        lo=np.min([g['c'][0] for g in s.F if g['op']=='+'],0)-.03; hi=np.max([g['c'][1] for g in s.F if g['op']=='+'],0)+.03; n=np.ceil((hi-lo)/h).astype(int)+1
        G=np.empty(n,F32); gy,gz=np.meshgrid(np.arange(n[1]),np.arange(n[2]),indexing='ij'); st=24
        for i in range(0,n[0],st):
            xs=np.arange(i,min(n[0],i+st)); p=np.empty((len(xs),n[1],n[2],3),F32); p[...,0]=(lo[0]+xs*h)[:,None,None]; p[...,1]=lo[1]+gy*h; p[...,2]=lo[2]+gz*h; G[xs]=s.campo(p.reshape(-1,3))[0].reshape(len(xs),n[1],n[2])
        g=openvdb.FloatGrid(.12); g.copyFromArray(G); V,T,Q=g.convertToPolygons(isovalue=0,adaptivity=0); V=V*h+lo; me=bpy.data.meshes.new('t'); me.from_pydata([tuple(v) for v in V.tolist()],[],[tuple(q) for q in Q.tolist()]+[tuple(q) for q in T.tolist()]); o=bpy.data.objects.new('t',me); C.objects.link(o)
        m=o.modifiers.new('s','SMOOTH'); m.factor=.5; m.iterations=1; m=o.modifiers.new('d','DECIMATE'); m.ratio=min(1,alvo/max(1,2*len(Q)+len(T))); m.use_collapse_triangulate=True
        ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); vs=np.array([v.co for v in ev.vertices],F32); ts=np.array([[*q.vertices] for q in ev.polygons if len(q.vertices)==3],np.int32); o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear(); bpy.data.objects.remove(o); return vs,ts
    def normais(s,v,e): 
        g=np.stack([s.campo(v+np.eye(3,dtype=F32)[i]*e)[0]-s.campo(v-np.eye(3,dtype=F32)[i]*e)[0] for i in range(3)],1); return g/np.maximum(np.linalg.norm(g,axis=1,keepdims=True),1e-9)
def ossoD(a,b,fr):   # osso com base destra: z ao longo, frente em -y
    z=(V3(b)-V3(a)).normalized(); f=V3(fr); f=(f-z*f.dot(z)).normalized(); y=-f; x=y.cross(z); m=Matrix((x,y,z)).transposed().to_4x4(); m.translation=V3(a); return m
def destra(m):
    if m.determinant()<0: m=m@Matrix.Scale(-1,4,(1,0,0))
    return m
class Corpo:
    """Junta esculturas e peças duras numa malha só. viz: ossos vizinhos, para a pele dobrar só nas juntas certas."""
    def __init__(s,ossos,pais): s.o=ossos; s.n=list(ossos); s.pais=pais; s.T=[]; s.K=[]; s.am={a:{a}|{b for b in ossos if pais.get(b)==a or pais.get(a)==b} for a in ossos}
    def barro(s,b,h,alvo,maciez=.016,eps=.004):
        v,t=b.malha(h,alvo); n=b.normais(v,eps); _,q,bo=b.campo(v); D=np.stack([bo.get(k,np.full(len(v),.12,F32)) for k in s.n],1); dono=D.argmin(1); W=np.exp(-(D-D.min(1,keepdims=True))/maciez); A=np.array([[1. if y in s.am[x] else 0. for y in s.n] for x in s.n],F32); W*=A[dono]
        nm=[MVI.index(g['m']) for g in b.F]; idv=np.array(nm)[q]; ti=np.full((len(v),3),.5,F32)
        for i,g in enumerate(b.F):
            if g['t'] is not None:
                ix=np.nonzero(q==i)[0]
                if len(ix): ti[ix]=g['t'](v[ix],n[ix]) if callable(g['t']) else g['t']
        fid=idv[t]; fid=np.where(fid[:,1]==fid[:,2],fid[:,1],fid[:,0]); s._tri(v[t].reshape(-1,3),n[t].reshape(-1,3),np.repeat(fid,3),np.full((len(t)*3,2),.5,F32),ti[t].reshape(-1,3),W[t].reshape(-1,len(s.n))); return v,n,ti
    def _tri(s,p,n,i,uv,ti,W): s.T.append((p.astype(F32),n.astype(F32),i.astype(np.int32),uv.astype(F32),ti.astype(F32),W.astype(F32)))
    def peca(s,pe,osso,M=None):       # peça dura (classe P) no sistema do osso
        M=s.o[osso] if M is None else M; o=pe.done() if isinstance(pe,P) else pe; ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); me=ev.to_mesh(); me.calc_loop_triangles(); nt=len(me.loop_triangles)
        if nt:
            L=np.array([list(t.loops) for t in me.loop_triangles]).ravel(); vi=np.array([l.vertex_index for l in me.loops]); co=np.array([v.co for v in me.vertices],F32); no=np.array([c.vector for c in me.corner_normals],F32); R=np.array(M,F32); cl=me.color_attributes[0].data; c=np.array([x.color[:] for x in cl],F32)
            tr=getattr(s,'troca',{}); nm=[MVI.index(tr.get(m.name,m.name)) for m in me.materials]; fi=np.repeat([nm[me.polygons[t.polygon_index].material_index] for t in me.loop_triangles],3); W=np.zeros((len(L),len(s.n)),F32); W[:,s.n.index(osso)]=1
            s._tri(co[vi[L]]@R[:3,:3].T+R[:3,3],no[L]@R[:3,:3].T,fi,np.stack([c[L,0],c[L,2]],1),np.full((len(L),3),.5,F32),W)
        ev.to_mesh_clear()
        if isinstance(pe,P): bpy.data.objects.remove(o)
        return s
    def tufos(s,v,n,ti,osso_de,sel,num,comp,larg,fluxo,pe=.5,mat='pelagem',sem=1):       # mechas de pelo que quebram a silhueta
        r=np.random.default_rng(sem); ix=np.nonzero(sel(v,n))[0]
        if not len(ix): return s
        ix=r.choice(ix,num); a,m,c=v[ix],n[ix],ti[ix]; f=fluxo(a) if callable(fluxo) else np.tile(np.array(fluxo,F32),(num,1)); f=f-(f*m).sum(1,keepdims=True)*m; f/=np.maximum(np.linalg.norm(f,axis=1,keepdims=True),1e-6); f=f+m*pe+r.normal(0,.16,(num,3)); f/=np.linalg.norm(f,axis=1,keepdims=True); l=np.cross(m,f); l/=np.maximum(np.linalg.norm(l,axis=1,keepdims=True),1e-6)
        k=(comp*r.uniform(.6,1.25,num))[:,None]; w=larg*r.uniform(.7,1.3,num)[:,None]; b=a-m*.004; q=np.stack([b-l*w,b+l*w,b+f*k, b+l*w,b-l*w,b+f*k],1).reshape(-1,3); W=osso_de(np.repeat(a,6,0)); cc=np.repeat(c*r.uniform(.80,1.18,(num,1)),6,0); cc[2::3]*=1.12; s.K.append([x.astype(F32) for x in (q,np.repeat(m,6,0),np.full(len(q),MVI.index(mat)),np.full((len(q),2),.5,F32),cc,W)]); return s
    def fecha(s,ao=True):
        p,n,i,uv,ti,W=[np.concatenate([t[k] for t in s.T]) for k in range(6)]; W/=W.sum(1,keepdims=True)
        if ao:
            me=bpy.data.meshes.new('ao'); q=len(p)//3; me.from_pydata(p.tolist(),[],np.arange(len(p)).reshape(-1,3).tolist()); me.polygons.foreach_set('use_smooth',[True]*q); me.normals_split_custom_set(n.tolist()); a=me.color_attributes.new('AO','FLOAT_COLOR','CORNER'); me.color_attributes.active_color=a; o=bpy.data.objects.new('ao',me); C.objects.link(o); me.materials.append(M('vivo')); S=bpy.context.scene; S.render.engine='CYCLES'; S.cycles.samples=20; S.render.threads_mode='FIXED'; S.render.threads=4; S.render.bake.target='VERTEX_COLORS'
            if S.world is None: S.world=bpy.data.worlds.new('w')
            S.world.light_settings.distance=.35; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.bake(type='AO'); v=np.empty(len(p)*4,F32); me.color_attributes['AO'].data.foreach_get('color',v); v=v.reshape(-1,4)[:,0]
            ch=np.round(p,4); _,inv=np.unique(ch,axis=0,return_inverse=True); inv=inv.ravel(); so=np.bincount(inv,v)/np.bincount(inv); v=so[inv]; bpy.data.objects.remove(o); ti=ti*(.30+.75*np.clip(v,0,1))[:,None]
        if s.K:      # mechas herdam o tom da pele, sem sombra própria
            q=[np.concatenate([t[k] for t in s.K]) for k in range(6)]; q[2]=q[2].astype(np.int32); q[4]=q[4]*.66; q[5]=q[5]/q[5].sum(1,keepdims=True); p,n,i,uv,ti,W=[np.concatenate([a,b]) for a,b in zip((p,n,i,uv,ti,W),q)]
        s.p,s.nn,s.i,s.uv,s.ti,s.W=p,n,i,uv,np.clip(ti,0,1),W; return s
    def pose(s,q):      # q: osso -> matriz nova; devolve posições e normais
        Mx=np.stack([np.array(q.get(k,s.o[k])@s.o[k].inverted(),F32) for k in s.n]); A=np.einsum('vb,bij->vij',s.W,Mx); n=np.einsum('vij,vj->vi',A[:,:3,:3],s.nn); return np.einsum('vij,vj->vi',A[:,:3,:3],s.p)+A[:,:3,3],n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9)
    def grava(s,arq,p=None,n=None):
        fixo=p is not None; p=s.p if p is None else p; n=s.nn if n is None else n; g=lambda a: np.stack([a[:,0],a[:,2],-a[:,1]],1); u=np.stack([(s.i+.02+.96*np.clip(s.uv[:,0],0,1))/64,1-s.uv[:,1]],1)
        o=np.argsort(-s.W,1)[:,:4]; w=np.take_along_axis(s.W,o,1); w[w<.02]=0; w/=w.sum(1,keepdims=True); w=np.round(w*255); w[:,0]+=255-w.sum(1); o=np.where(w>0,o,0)
        R=np.concatenate([np.round(g(p),5),np.round(g(n),2),np.round(u,5),np.round(np.sqrt(s.ti),2),o,w],1).astype(F32); U,idx,inv=np.unique(R,axis=0,return_index=True,return_inverse=True); ix=inv.ravel().reshape(-1,3)[:,::-1].ravel().astype(np.int32); S_=Matrix(((1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))
        with open(arq,'wb') as f:
            f.write(struct.pack('<4i',0x4F505243,len(U),len(ix),0 if fixo else len(s.n)))
            if not fixo:
                for k in s.n: b=k.encode(); f.write(struct.pack('<i',len(b))+b); m=S_@s.o[k]@S_.inverted(); f.write(struct.pack('<12f',*[m[r][c] for c in range(4) for r in range(3)]))
            f.write(U.astype('<f4').tobytes()+ix.astype('<i4').tobytes())
        print('CORPO',arq.split('/')[-1],len(U),'vértices',len(ix)//3,'faces')
    def objeto(s,q,nome='pele'):       # para os ícones
        p,n=s.pose(q); me=bpy.data.meshes.new(nome); me.from_pydata(p.tolist(),[],np.arange(len(p)).reshape(-1,3).tolist()); ids=s.i[::3]; us=sorted(set(ids.tolist())); a=me.color_attributes.new('T','FLOAT_COLOR','CORNER'); a.data.foreach_set('color',np.concatenate([s.ti*2,np.ones((len(p),1),F32)],1).ravel()); me.polygons.foreach_set('use_smooth',[True]*(len(p)//3)); me.normals_split_custom_set(n.tolist())
        for u in us:
            nm='T_'+MVI[u]
            if nm not in MATS: m=MATS[nm]=bpy.data.materials.new(nm); m.use_nodes=True; nt=m.node_tree; b=next(x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'); at=nt.nodes.new('ShaderNodeAttribute'); at.attribute_name='T'; mx=nt.nodes.new('ShaderNodeVectorMath'); mx.operation='MULTIPLY'; mx.inputs[1].default_value=COL[MVI[u]]; nt.links.new(at.outputs['Color'],mx.inputs[0]); nt.links.new(mx.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=max(.25,MV[MVI[u]][3]); b.inputs['Metallic'].default_value=MV[MVI[u]][2]
            me.materials.append(MATS[nm])
        me.polygons.foreach_set('material_index',[us.index(x) for x in ids.tolist()]); o=bpy.data.objects.new(nome,me); C.objects.link(o); return o
