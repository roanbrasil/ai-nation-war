"""blender -b --factory-startup --python-exit-code 1 -P Art/passageiros.py -- destino"""
from pathlib import Path
import sys, os, tempfile
import bpy
art=Path(__file__).resolve().parent
destino=Path(sys.argv[sys.argv.index('--')+1]).resolve()
destino.mkdir(exist_ok=True, parents=True)
# Os geradores do jogo compartilham o registro de materiais e o esqueleto.
with tempfile.TemporaryDirectory() as temp:
    os.environ['SO']='refem operario medico soldado'
    sys.argv=['blender','--',temp]
    ctx={'__file__':str(art/'modelos.py'),'__name__':'__main__'}
    source=(art/'modelos.py').read_text().split('def unico(o):')[0]
    exec(compile(source,str(art/'modelos.py'),'exec'),ctx)
    pose=ctx['pose_livre']
    poses={
        'sentado':pose((0,0,.52),((-.18,-.35,.63),(.18,-.35,.63)),((-.14,-.43,.09),(.14,-.43,.09)),.055,cot=(.8,1,0)),
        'embarque':pose((0,0,.90),((-.26,-.26,.95),(.25,.17,.92)),((-.14,-.23,.21),(.14,.20,.095)),.13,cot=(.65,1,-.3)),
        'piloto':pose((0,0,.56),((-.255,-.45,.93),(.255,-.45,.93)),((-.19,-.56,.09),(.19,-.56,.09)),.10,cot=(.75,.5,-.65))}
    for base,role in [('refem','civil'),('operario','tecnico'),('medico','socorrista'),('soldado','militar')]:
        for action,positions in poses.items():
            body=ctx['CORPOS'][base].objeto(positions,role+'_'+action)
            bpy.ops.object.select_all(action='DESELECT')
            body.select_set(True)
            bpy.ops.export_scene.gltf(filepath=str(destino/(role+'-'+action+'.glb')),use_selection=True,
                export_apply=True,export_vertex_color='NONE',export_animations=False,export_yup=True)
    (destino/'materiais.json').write_bytes((Path(temp)/'materiais.json').read_bytes())
