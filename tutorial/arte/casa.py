# blender -b --factory-startup --python-exit-code 1 -P arte/casa.py -- Jogo/casa.glb
import bpy, sys, math

saida = sys.argv[sys.argv.index("--") + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)


def material(nome, cor, metal=0.0, aspero=0.6, brilho=0.0):
    m = bpy.data.materials.new(nome)
    m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    p.inputs["Base Color"].default_value = (*cor, 1)
    p.inputs["Metallic"].default_value = metal
    p.inputs["Roughness"].default_value = aspero
    if brilho:
        p.inputs["Emission Color"].default_value = (*cor, 1)
        p.inputs["Emission Strength"].default_value = brilho
    return m


CLARO = material("claro", (0.78, 0.80, 0.82))
ESCURO = material("escuro", (0.05, 0.06, 0.08), metal=0.6, aspero=0.4)
LUZ = material("luz", (0.25, 0.85, 1.0), brilho=3)
TIME = material("time", (0.10, 0.45, 0.90))      # o jogo troca esta cor pela do jogador


def caixa(x, y, z, lx, ly, lz, mat, chanfro=0.04):
    """x, y: centro. z: base da peça. Assim nada nasce enterrado nem flutuando."""
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, z + lz / 2))
    o = bpy.context.object
    o.scale = (lx, ly, lz)
    bpy.ops.object.transform_apply(location=False, scale=True)
    o.data.materials.append(mat)
    if chanfro:
        b = o.modifiers.new("chanfro", "BEVEL")
        b.width, b.segments = chanfro, 2
    return o


def janela(x, y, z, virada=False):
    a, b = (0.04, 0.26) if virada else (0.26, 0.04)
    caixa(x, y, z, a, b, 0.20, LUZ, 0.01)


def antena(x, y, z, alto):
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.025, depth=alto, location=(x, y, z + alto / 2))
    bpy.context.object.data.materials.append(ESCURO)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.06, location=(x, y, z + alto))
    bpy.context.object.data.materials.append(LUZ)


caixa(0, 0, 0.00, 2.0, 2.0, 0.12, ESCURO)        # piso
caixa(0, 0, 0.12, 1.6, 1.6, 0.80, CLARO)         # térreo
caixa(0, 0, 0.92, 1.7, 1.7, 0.08, TIME)          # faixa do jogador
caixa(-0.15, 0.15, 1.00, 1.0, 1.0, 0.55, CLARO)  # andar de cima
caixa(-0.15, 0.15, 1.55, 1.1, 1.1, 0.06, ESCURO) # telhado
caixa(0, -0.82, 0.12, 0.42, 0.06, 0.52, ESCURO, 0.02)  # porta
for x in (-0.52, 0.52):
    janela(x, -0.81, 0.50)
for y in (-0.4, 0.0, 0.4):
    janela(0.81, y, 0.50, virada=True)
for x in (-0.40, 0.10):
    janela(x, -0.36, 1.20)
antena(0.55, 0.55, 1.00, 0.9)

bpy.ops.object.select_all(action="SELECT")
for o in bpy.context.selected_objects:
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))
bpy.ops.export_scene.gltf(filepath=saida, export_format="GLB", export_apply=True)
print("PRONTO", saida, sum(len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH"), "faces")
