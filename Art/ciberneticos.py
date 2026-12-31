# Unidades originais no esqueleto de 13 ossos do jogo.
def hibrido(k,cor,visor):
    if _so and k not in _so: return
    O=ossos_pessoa()
    cp=Corpo(O,PAIS)
    cp.barro(rosto_(O,'medico',.12),.0034,3600,.02,.0022)
    for osso in ('tronco','quadril'):
        p=P('modulo')
        liso(osso,p,0)
        if osso=='tronco':
            for side in (-1,1):
                p.box((side*.097,-.112,.405),(.147,.052,.18),cor,(0,-side*.19,0),.018)
                p.box((side*.096,-.143,.42),(.083,.009,.017),'luzn',bev=.003)
            band(p,(0,-.139,.295),.067)
        cp.peca(p,osso)
    for side,l in [(-1,'E'),(1,'D')]:
        for bone in ('braco','ante','coxa','canela','pe'):
            p=P('membro')
            (endo if side==-1 and bone in ('braco','ante') else liso)(bone,p,side if bone=='pe' else -side)
            if bone=='braco':
                p.ball((0,.005,.015),.092,cor,(1,1.04,1.18))
            cp.peca(p,bone+l)
    h=P('implantes')
    for side in (-1,1):
        h.ball((.031*side,-.092,.174),.006,'preto')
        h.cyl((side*.083,.002,.17),.046,.037,cor,(0,H,0),20)
        h.cyl((side*.105,.002,.17),.023,.013,'luzn',(0,H,0),16)
        h.rod((side*.076,.0,.16),(side*.056,-.067,.106),.011,'grafite')
    if visor:
        h.box((-.039,-.096,.175),(.074,.028,.042),'grafite',bev=.009)
        h.cyl((-.04,-.114,.176),.014,.018,'luzn',(H,0,0),18)
    else:
        h.rod((.084,-.022,.19),(.04,-.09,.207),.01,'titanio')
        h.rod((.085,.014,.17),(.102,.045,.32),.005,'cromo')
    cp.peca(h,'cabeca')
    cp.fecha(); cp.grava(f'{OUT}/{k}.corpo'); CORPOS[k]=cp
    viva(k,fuzil(P('arma'),'plasma')); POSE[k]=POSE['humanoide']

def atlas(n,p,s):
    if n=='tronco':
        perfil(p,[(-.42,.29),(-.22,.04),(.28,.06),(.39,.61),(-.16,.72),(-.43,.53)],.65,'grafite',.51,.045)
        for side in (-1,1):
            p.box((side*.245,-.11,.47),(.21,.54,.36),'pintura2',(0,side*.16,0),.035)
            for i in range(5): p.box((side*.247,-.39,.34+i*.05),(.14,.032,.024),'preto',bev=.006)
            p.rod((side*.15,.25,.48),(side*.26,.37,.95),.026,'nacao')
        p.cyl((0,-.425,.4),.105,.07,'metal',(H,0,0),24)
        p.cyl((0,-.467,.4),.075,.02,'luzn',(H,0,0),24)
    elif n=='cabeca':
        p.cyl((0,0,.135),.13,.12,'titanio',n=12)
        p.box((0,-.08,.19),(.26,.19,.088),'vidro',bev=.025)
        for i in (-1,0,1): p.ball((i*.067,-.177,.19),.016,'luzn')
    elif n=='quadril': p.box((0,0,0),(.42,.28,.23),'metal',bev=.055)
    elif n in ('coxa','canela','braco','ante'):
        L=.42 if n in ('coxa','canela') else .28
        p.cyl((0,0,0),.106,.19,'metal',(0,H,0),16)
        p.cyl((0,0,0),.056,.213,'nacao',(0,H,0),12)
        p.box((0,0,L*.52),(.16,.18,L*.81),'pintura',(0,0,.18*s),.035)
        pistao(p,(.083,0,.04),(.084,0,L-.02),.025)
        if n=='ante':
            p.box((0,-.03,.24),(.215,.24,.22),'grafite',bev=.03)
            p.cyl((0,-.03,.395),.068,.145,'cromo',n=12)
            p.cyl((0,-.03,.47),.046,.015,'luzn',n=12)
    else:
        for a in (-1,1):
            p.box((.066*a,-.067,.005),(.119,.374,.12),'titanio',bev=.025)
            p.box((.066*a,-.067,-.04),(.115,.364,.052),'borracha',bev=.01)

hibrido('aurora','branco',True)
hibrido('vetor','titanio',False)
if not _so or 'atlas' in _so:
    andr('atlas',ossos_robo(.345,.1425,.17),atlas,False,'tita')
