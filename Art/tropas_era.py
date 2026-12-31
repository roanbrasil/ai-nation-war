# Tropas e operários por era, sobre a mesma escultura e os mesmos ossos de pessoas.py.
# _e0 Sobrevivência (trapos e sucata) | sem sufixo: Indústria | _e2 Grafeno (placas brancas, visor) | _e3 Nuclear (exoesqueleto e reator)
TROCA={
 'e2':dict(farda='farda3',colete='casca',capacete='casca',lona='casca',pintura2='casca'),
 'e3':dict(farda='farda2',colete='casca',capacete='casca',lona='grafite',pintura2='casca',luva='grafite',bota='grafite'),
 'op_e2':dict(lona='farda3',jeans='farda3',branco='luzn',colete='luzn',bota='grafite',pau='titanio'),
 'op_e3':dict(lona='farda2',jeans='farda2',branco='plasma',colete='plasma',colete2='casca',bota='grafite',pau='titanio'),
 'op_e0':dict(lona='saco',jeans='trapo'),'e0':dict(farda='trapo')}
def _pinta(p,t): p.m=[t.get(x,x) for x in p.m]; return p
def trapos(cp,k):
    t=P('g'); h=P('g'); sold=k=='soldado'
    for s in(-1,1): h.ball((.0315*s,-.0905,.1743),.0062,'pau',(1,.62,1),10); h.ball((.0315*s,-.0938,.1743),.0030,'preto',(1,.45,1),8)
    loft(t,[((0,.004,.050),.172,.130,2.4),((0,.004,.056),.181,.138,2.4),((0,.004,.082),.178,.136,2.4),((0,.004,.088),.166,.125,2.4)],'pau',26,1); cano(t,[(.05,-.135,.07),(.065,-.148,.0),(.055,-.142,-.08)],.010,'pau',6)
    cano(t,[(-.075,-.07,.555),(0,-.105,.525),(.075,-.07,.555),(.095,.01,.575),(.06,.085,.575),(-.06,.085,.575),(-.095,.01,.575),(-.075,-.07,.555)],.034,'nacao',10,3); mole(t,(.055,-.125,.44),(.07,.03,.17),'nacao',(.05,0,.15))      # cachecol da nação
    cano(t,[(-.13,-.10,.52),(-.03,-.165,.36),(.10,-.155,.18),(.17,-.06,.06)],.013,'bota',6); cano(t,[(-.13,.08,.52),(-.02,.15,.36),(.10,.145,.18),(.17,.05,.06)],.013,'bota',6); mole(t,(.195,.02,-.03),(.07,.17,.17),'saco'); band(t,(0,.138,.30),.11,(0,0,pi))
    if sold:
        for z,x,m in((.38,-.02,'ferrug'),(.27,.015,'aco'),(.165,-.01,'ferrug')): mole(t,(x,-.146,z),(.27-.1*(.38-z),.022,.115),m,(.04,0,.03*x*50),6); [t.ball((x+q*.11,-.160,z+.03),.007,'metal',seg=6) for q in(-1,1)]
        loft(t,[((-.16,.19,.12),.05,.05),((-.15,.19,.12),.062,.062),((.15,.19,.12),.062,.062),((.16,.19,.12),.05,.05)],'colete',14,1,(0,1,0))
        loft(h,[((0,.004,.205),.105,.124,2),((0,.004,.210),.110,.129,2),((0,.004,.270),.103,.121,2),((0,.004,.318),.080,.096,2.2),((0,.004,.324),.05,.06),((0,.004,.326),.004,.005)],'ferrug',22,2); loft(h,[((0,.004,.216),.112,.131),((0,.004,.219),.115,.134),((0,.004,.240),.113,.132),((0,.004,.243),.108,.127)],'nacao',22,1); [h.ball((.111*math.cos(a),.004+.130*math.sin(a),.262),.007,'metal',seg=6) for a in[i*pi/4 for i in range(8)]]
        loft(h,[((0,-.050,.065),.052,.056,2.3),((0,-.044,.085),.066,.070,2.3),((0,-.040,.125),.073,.079,2.3),((0,-.038,.142),.070,.078,2.3)],'trapo',18,2)      # lenço no rosto
    else:
        loft(h,[((0,.012,.196),.092,.110),((0,.012,.200),.099,.117),((0,.012,.226),.099,.117),((0,.012,.230),.094,.112),((0,.014,.275),.086,.104),((0,.018,.318),.052,.064),((0,.02,.335),.006,.007)],'nacao',22,2)      # gorro
        for s in(-1,1): h.cyl((.036*s,-.098,.236),.026,.030,'pau',(H,0,0),14); h.cyl((.036*s,-.115,.236),.020,.006,'vidro',(H,0,0),14)
        loft(t,[((0,-.004,.10),.166,.126,2.5),((0,-.006,.16),.174,.133,2.5),((0,-.010,.36),.200,.146,2.6),((0,.002,.46),.186,.130,2.5),((0,.012,.52),.130,.100,2.3)],lambda i,j:'trapo' if (int(j*7)+int(i*4))%3 else 'colete',26,4)
    cp.peca(h,'cabeca'); cp.peca(t,'tronco')
    for l,s in(('E',-1),('D',1)):
        sp=P('g'); sola_(sp); cp.peca(sp,'pe'+l); n=P('g'); [loft(n,[((0,0,z),.060,.066),((0,0,z+.005),.066,.072),((0,0,z+.026),.066,.072),((0,0,z+.031),.060,.066)],'saco',14,1) for z in(.17,.22,.27)]; cp.peca(n,'canela'+l)
        u=P('g'); loft(u,[((0,0,.10),.060,.064),((0,0,.105),.069,.073),((0,0,.150),.067,.071),((0,0,.155),.058,.062)],'nacao',16,1)
        if sold and s<0: [loft(u,[((0,0,z),.070,.073),((0,0,z+.006),.088,.090),((0,0,z+.030),.088,.090),((0,0,z+.036),.070,.073)],'borracha',18,1) for z in(-.055,-.012,.031)]      # ombreira de pneu
        cp.peca(u,'braco'+l)
def placas(cp,k,era):
    e3=era=='e3'; op=k=='operario'; med=k=='medico'; L='plasma' if e3 else 'luzn'; t=P('g'); h=P('g')
    if not op:
        for s in(-1,1): mole(t,(.082*s,-.176,.385),(.150,.046,.140),'casca',(.10,0,-.12*s),6); t.box((.082*s,-.2015,.372),(.085,.006,.010),L,(.10,0,-.12*s),0)
        mole(t,(0,-.180,.30),(.10,.040,.07),'grafite'); t.cyl((0,-.202,.30),.022,.008,L,(H,0,0),16)
        if med: t.box((.0,-.2065,.40),(.018,.006,.07),'verm',bev=0); t.box((0,-.2065,.40),(.07,.006,.018),'verm',bev=0)
    else: t.cyl((0,-.166,.30),.026,.012,'grafite',(H,0,0),16); t.cyl((0,-.174,.30),.017,.006,L,(H,0,0),16)
    if op: mole(t,(0,.175,.32),(.24,.09,.30),'casca'); [t.box((.07*s,.222,.32),(.016,.006,.20),L,bev=0) for s in(-1,1)]; band(t,(0,.2235,.33),.095,(0,0,pi))
    if e3:      # reator nas costas
        y=.215 if op else .345; loft(t,[((0,y,.10),.10,.05,3),((0,y,.12),.13,.06,3),((0,y,.52),.13,.06,3),((0,y,.54),.10,.05,3)],'grafite',20,1)
        for s in(-1,1): t.cyl((.064*s,y+.05,.32),.034,.30,'plasma',n=14); [t.cyl((.064*s,y+.05,z),.043,.045,'casca',n=16) for z in(.16,.32,.48)]
        band(t,(0,y+.0625,.42),.07,(0,0,pi)); mole(t,(0,.150,.05),(.07,.05,.13),'titanio')
    # cabeça: visor (Grafeno) ou capacete fechado (Nuclear)
    if e3:
        loft(h,[((0,-.014,.03),.062,.068,2.3),((0,-.030,.08),.070,.082,2.4),((0,-.030,.13),.086,.094,2.4),((0,-.028,.20),.097,.104,2.4),((0,-.026,.232),.098,.104,2.4)],'casca',26,3); loft(h,[((0,-.034,.150),.080,.096,2.5),((0,-.034,.156),.090,.106,2.5),((0,-.032,.194),.096,.109,2.5),((0,-.032,.200),.086,.100,2.5)],'plasma',26,1); [h.cyl((.040*s,-.112,.090),.019,.030,'grafite',(H,0,0),12) for s in(-1,1)]; mole(h,(0,.0,.340),(.030,.17,.030),'nacao')
    else:
        loft(h,[((0,-.040,.146),.074,.082,2.5),((0,-.040,.152),.084,.093,2.5),((0,-.038,.206),.090,.096,2.5),((0,-.038,.212),.080,.088,2.5)],'vidro',26,1); loft(h,[((0,-.040,.205),.084,.094,2.5),((0,-.040,.207),.092,.0985,2.5),((0,-.040,.213),.092,.0985,2.5),((0,-.040,.215),.084,.094,2.5)],'luzn',26,1); mole(h,(0,.02,.338),(.026,.13,.020),'nacao')
    for s in(-1,1): h.cyl((.110*s,.010,.160),.034,.030,'casca',(0,H,0),18); h.cyl((.127*s,.010,.160),.018,.005,L,(0,H,0),14)
    cp.peca(h,'cabeca'); cp.peca(t,'tronco')
    for l,s in(('E',-1),('D',1)):
        u=P('g'); loft(u,[((0,0,-.085),.034,.036),((0,0,-.078),.066,.068),((0,0,-.045),.088,.090,2.4),((0,0,-.004),.092,.094,2.4),((0,0,.004),.082,.084,2.4)],'casca',20,2)
        if op: loft(u,[((0,0,.02),.062,.064),((0,0,.025),.071,.074),((0,0,.085),.069,.072),((0,0,.09),.058,.062)],'nacao',16,1)
        cp.peca(u,'braco'+l)
        a=P('g'); loft(a,[((0,0,.035),.050,.053),((0,0,.042),.060,.064,2.5),((0,0,.155),.052,.055,2.5),((0,0,.162),.042,.045)],'casca',16,2); loft(a,[((0,0,.092),.056,.060,2.5),((0,0,.094),.0605,.0640,2.5),((0,0,.104),.0600,.0635,2.5),((0,0,.106),.055,.059,2.5)],L,16,1); cp.peca(a,'ante'+l)
        x=P('g'); mole(x,(0,-.080,.19),(.120,.050,.20),'casca',(-.04,0,0),6); x.box((0,-.1055,.19),(.012,.005,.12),L,(-.04,0,0),0)
        n=P('g'); mole(n,(0,-.062,.17),(.100,.050,.20),'casca',(.02,0,0),6)
        if e3:      # pernas e braços do exoesqueleto
            f=-s; x.rod((f*.112,.01,-.02),(f*.096,.01,.43),.017,'titanio',n=8); x.cyl((f*.112,.01,-.02),.045,.030,'grafite',(0,H,0),16); n.cyl((f*.092,.0,.0),.044,.032,'grafite',(0,H,0),16); n.cyl((f*.110,.0,.0),.022,.006,'plasma',(0,H,0),14); n.rod((f*.092,.0,.0),(f*.074,.01,.37),.015,'titanio',n=8)
            g=P('g'); g.rod((0,.062,-.01),(0,.052,.21),.013,'titanio',n=8); g.cyl((0,.045,-.01),.036,.11,'grafite',(0,H,0),14); cp.peca(g,'ante'+l)
        cp.peca(x,'coxa'+l); cp.peca(n,'canela'+l)
def sucata(g):      # cano de água, madeira e fita
    g.box((0,.0,.030),(.040,.34,.055),'pau',bev=.012); g.box((0,.215,.005),(.040,.15,.115),'pau',(.10,0,0),.018); g.box((0,.045,-.035),(.032,.045,.10),'pau',(-.28,0,0),.01); g.rod((0,-.10,.055),(0,-.62,.055),.017,'ferrug',n=10); g.rod((0,-.15,.022),(0,-.46,.022),.022,'pau',n=8); [g.cyl((0,y,.045),.036,.032,m,(H,0,0),10) for y,m in((-.20,'saco'),(-.33,'nacao'),(-.44,'saco'))]; g.cyl((0,-.63,.055),.024,.05,'metal',(H,0,0),10); g.box((0,-.06,-.045),(.030,.055,.12),'ferrug',(.12,0,0),.006); g.box((.034,-.02,.06),(.03,.05,.02),'metal',bev=.004); return g
def trilho(g,longo=False):      # dois trilhos com plasma no meio
    L=.62 if longo else .42; g.box((0,-.02,.035),(.056,.32,.085),'casca',bev=.016); g.box((0,.045,-.035),(.034,.045,.105),'grafite',(-.28,0,0),.01); g.box((0,.215,.025),(.044,.13,.10),'grafite',(.05,0,0),.016); [g.box((0,-.16-L/2,.045+.030*q),(.036,L,.022),'casca',bev=.005) for q in(-1,1)]; g.box((0,-.16-L/2,.045),(.018,L*.97,.032),'plasma',bev=0); [g.box((0,-.20-i*.13,.045),(.050,.026,.098),'grafite',bev=.006) for i in range(int(L/.13)+1)]; g.cyl((0,.03,-.005),.030,.10,'plasma',(H,0,0),12); g.box((0,-.05,.098),(.034,.10,.032),'grafite',bev=.008)
    if longo: g.rod((0,.05,.130),(0,-.20,.130),.024,'grafite',n=12); g.cyl((0,-.215,.130),.029,.03,'casca',(H,0,0),14); g.cyl((0,-.232,.130),.023,.004,'plasma',(H,0,0),12)
    return g
def arma_era(k,era):
    g=P('arma'); L='plasma' if era=='e3' else 'luzn'
    if era=='e0': return sucata(g)
    if k in('soldado','comando'): return trilho(g) if era=='e3' else _pinta(fuzil(g,'plasma'),dict(grafite='casca'))
    if k=='atirador': return trilho(g,True) if era=='e3' else _pinta(fuzil(g,'longo'),dict(pintura2='casca',vidro='luzn'))
    if k=='foguete': lanca(g); [g.cyl((0,y,.10),.066,.02,L,(H,0,0),18) for y in(-.50,-.42,.06)]; return _pinta(g,dict(pintura='casca',verm=L))
    maleta(g); g.box((0,0,-.045),(.05,.20,.02),L,bev=.004); return g
def tropa(k,era):
    nome=f'{k}_{era}'
    if _so and nome not in _so: return
    op=k=='operario'; tr=TROCA[('op_' if op else '')+era]; O=ossos_pessoa(); cp=Corpo(O,PAIS); b=corpo_(O,k)
    for g in b.F: g['m']=tr.get(g['m'],'farda3' if g['m']=='pele' and era=='e2' else 'farda2' if g['m']=='pele' and era=='e3' else g['m'])
    cp.barro(b,.0085,8000); cp.barro(rosto_(O,k,{'operario':.75,'soldado':.35,'foguete':.6,'atirador':.8,'medico':.1,'comando':0}[k]),.0034,3000,.02,.0022)
    for l in 'ED':
        b=mao_(O,l,k)
        for g in b.F: g['m']={'e0':'bota'}.get(era,'grafite') if g['m']=='luva' else g['m']
        cp.barro(b,.0042,800)
    if era=='e0': trapos(cp,k)
    else: cp.troca=tr; equipa(cp,k); cp.troca={}; placas(cp,k,era)
    cp.fecha(); cp.grava(f'{OUT}/{nome}.corpo'); CORPOS[nome]=cp
    if op:
        c=P('carga'); mole(c,(0,.24,.30),(.34,.24,.42),'saco' if era=='e0' else 'casca',e=2.6 if era=='e0' else 5); 
        if era!='e0': [c.box((x,.363,.30),(.02,.006,.26),'plasma' if era=='e3' else 'luzn',bev=0) for x in(-.09,.09)]
        fe=dict(pau='titanio',aco='plasma' if era=='e3' else 'luzn') if era!='e0' else dict(aco='ferrug'); viva(nome,c,*[_pinta(f(P(n)),fe) for f,n in((picareta,'picareta'),(machado,'machado'),(martelo,'martelo'))])
    else: viva(nome,arma_era(k,era))
    POSE[nome]=POSE[k]
for _k,_es in(('operario',('e0','e2','e3')),('soldado',('e0','e2','e3')),('foguete',('e2','e3')),('atirador',('e2','e3')),('medico',('e2','e3')),('comando',('e3',))):
    for _e in _es: tropa(_k,_e)
