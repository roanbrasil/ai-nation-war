# Frota do AI Nation WAR. Unidades em metros, frente em -Y.
def cabine(p, y, z, w, c):
    perfil(p,[(y-1,z),(y-.65,z+.55),(y+.35,z+.64),(y+.6,z)],w,'vidro',w*.82,.035)
    p.box((0,y,z+.62),(w*.88,1.04,.075),c,bev=.03)
    for s in (-1,1):
        p.box((s*w*.34,y-.975,z+.01),(.28,.06,.08),'farol',bev=.012)

def frota(k):
    p=P('corpo')
    lados=(-1,1)
    if k=='onibus':
        p.box((0,0,.9),(2.25,7.6,.48),'grafite',bev=.1)
        p.box((0,-2.7,1.34),(2.18,2,.58),'pintura',bev=.09)
        cabine(p,-2.76,1.61,2.14,'pintura2')
        p.box((0,1,1.96),(2.1,5.42,1.84),'pintura',bev=.12)
        for s in lados:
            for i in range(6):
                p.box((s*1.05,-1.21+.86*i,2.2),(.065,.69,.52),'vidro',bev=.03)
                p.box((s*1.05,-1.21+.86*i,1.5),(.07,.82,.13),'nacao',bev=.01)
            p.box((.47*s,3.72,1.89),(.86,.1,1.64),'pintura2',bev=.03)
            p.box((.46*s,3.78,2.2),(.63,.04,.5),'vidro',bev=.01)
        p.box((0,3.82,.65),(1.96,.46,.1),'aco',bev=.025)
        viva(k,p,pneu(.57,.44))
        return
    if k=='barco':
        perfil(p,[(-4,.6),(-2.8,-.48),(3.52,-.48),(3.8,.68)],2.12,'navio',2.8,.08)
        p.box((0,.48,.98),(2.35,5.5,.82),'branco',bev=.12)
        p.box((0,.65,1.72),(2.14,5.14,.83),'vidro',bev=.12)
        p.box((0,.65,2.14),(2.56,5.36,.14),'nacao',bev=.06)
        for s in lados:
            for j in range(7): p.box((s*1.08,-1.8+.81*j,1.74),(.09,.08,.84),'branco',bev=.01)
            p.cyl((.85*s,3.75,.24),.29,.83,'grafite',(H,0,0))
    elif k in ('aviao','nave','interceptor'):
        asa_fixa=k=='aviao'
        combate=k=='interceptor'
        w=1.42 if combate else 2.38
        perfil(p,[(-4.5,.12),(-3.4,-.77),(3.24,-.77),(4.2,.25),(3,1),(-2.3,.92)],w,'grafite' if combate else 'pintura',w*.76,.13)
        cabine(p,-3,.61,w*.75,'pintura2')
        for s in lados:
            if asa_fixa:
                asa(p,(s*.7,-1.6,.72),3.45,(s*6.5,1.15,1.12),1.13,.12,'pintura2')
                asa(p,(s*.52,2.42,.84),1.76,(s*2.85,3.67,1.15),.81,.13,'nacao')
                for x in [2.5,4.15]:
                    p.cyl((x*s,.26,.28),.44,1.75,'metal',(H,0,0),24)
                    p.cyl((x*s,-.64,.28),.35,.05,'preto',(H,0,0),24)
            else:
                for y in (-1.8,1.72):
                    p.box((s*1.44,y,.04),(2.21,.87,.33),'metal',bev=.09)
                    p.ring((s*2.53,y,.04),.9,.21,'nacao')
                    p.cyl((s*2.53,y,.04),.72,.2,'preto',n=32)
                    p.ring((s*2.53,y,.15),.50,.046,'luzn')
            perfil(p,[(1.6,.62),(3.1,2.21),(3.84,2.19),(3.62,.62)],.16,'nacao',.08,.02,p=(s*.69,0,0))
            for j in range(6):
                p.box((s*w*.44,-1.8+.78*j,.29),(.16,.52,.27),'luzn' if combate else 'vidro',bev=.04)
            if combate:
                p.rod((s*.86,-1,-.38),(s*.86,-3.88,-.38),.14,'metal')
                p.cyl((s*.86,-3.88,-.38),.09,.1,'brasa',(H,0,0))
        if not combate:
            p.box((0,3.78,.03),(1.73,.13,1.35),'aco',(-.7,0,0),.06)
    else:
        perfil(p,[(-3,.6),(-2.3,.35),(2.34,.35),(3,1.28),(2.28,1.66),(-1.8,1.42)],2.36,'pintura',1.88,.11)
        cabine(p,-1.5,1.26,1.88,'grafite')
        for s in lados:
            for y in (-1.68,1.68):
                p.cyl((1.26*s,y,.48),.72,.44,'grafite',n=18)
                p.ring((1.26*s,y,.38),.71,.044,'luzn')
                p.cyl((1.26*s,y,.73),.56,.13,'pintura2',n=18)
            p.box((s*1.09,.38,1.06),(.14,3.1,.19),'nacao',bev=.05)
        if k=='levitador':
            p.box((0,.99,1.76),(1.72,2.85,.65),'vidro',bev=.14)
            p.box((0,.99,2.12),(1.9,3,.15),'pintura2',bev=.06)
        else:
            p.cyl((0,1,1.68),.87,.45,'metal')
            for s in lados: p.rod((s*.61,.9,1.82),(s*.61,-2.64,1.82),.13,'aco')
    viva(k,p)

for _tipo in ('onibus','barco','aviao','nave','interceptor','levitador','sentinela'): frota(_tipo)
