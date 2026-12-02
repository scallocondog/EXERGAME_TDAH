# Utilidades compartidas por los scripts de modelos de MoviMente (Blender 5.x, sin interfaz).
# Los modelos son originales del equipo. Todos usan una sola textura de paleta (Paleta.png):
# cada parte apunta sus UV al centro de la celda de su color, como los kits low-poly.
import math
import os

import bmesh
import bpy
from mathutils import Vector, noise

# Solo se agregan colores al final: el índice de cada uno es su celda en la textura.
PALETA = [
    ("naranja", "#FF8A1C"), ("naranja_osc", "#E4610F"), ("hoja", "#56C24A"), ("hoja_osc", "#2F8F3A"),
    ("tallo", "#7A4B2A"), ("uva", "#9150DE"), ("uva_osc", "#6B32B5"), ("pez", "#2F8CF0"),
    ("pez_osc", "#1D5FC4"), ("vientre", "#D2EEFF"), ("blanco", "#FFFFFF"), ("negro", "#1B1F2A"),
    ("mimbre", "#DDA662"), ("mimbre_osc", "#B57937"), ("mimbre_borde", "#94602E"), ("crema", "#FFF3DC"),
    ("piedra", "#A3A19B"), ("piedra_osc", "#7F7D78"), ("oro", "#F7C843"), ("oro_osc", "#D3961C"),
    ("gema", "#4FC0FF"), ("gema_osc", "#1F7BE0"), ("rojo", "#E8343B"), ("amarillo", "#FFD43F"),
    ("gris_claro", "#D9DEE2"), ("gris", "#9AA5AE"), ("cristal", "#E9FBFF"), ("cristal_osc", "#9FD8EE"),
    # Ambiente: apagados, para que el fondo no compita con las piezas (RNF-05).
    ("copa", "#7DBF5E"), ("copa_osc", "#5A9E48"), ("tronco", "#8B5E3C"), ("colina", "#A6CF7E"),
    ("colina_osc", "#8DBD68"), ("rosa", "#F5AFC2"), ("rosa_osc", "#E48FA8"), ("madera", "#C4935F"),
    ("madera_osc", "#A0723F"), ("marmol", "#F1EBDD"), ("marmol_osc", "#D6CCB7"), ("teja", "#B96A58"),
    ("teja_osc", "#97503F"), ("arena", "#EAD9AC"), ("arena_osc", "#D2BC8B"), ("coral", "#E5948A"),
    ("coral_osc", "#CC776E"), ("lila", "#B6A2D6"), ("lila_osc", "#9883BD"), ("alga", "#76A657"),
    ("alga_osc", "#5A8842"), ("roca", "#9A958B"), ("roca_osc", "#7B766D"), ("agua", "#24767A"),
]
COLUMNAS = 8
CELDA = 16
LADO = COLUMNAS * CELDA
INDICE = {nombre: i for i, (nombre, _) in enumerate(PALETA)}
MATERIAL = None


def hex_rgb(valor):
    valor = valor.lstrip("#")
    return tuple(int(valor[i:i + 2], 16) / 255 for i in (0, 2, 4))


def uv_de(color):
    i = INDICE[color]
    return ((i % COLUMNAS + 0.5) / COLUMNAS, (i // COLUMNAS + 0.5) / COLUMNAS)


def preparar(ruta_paleta):
    """Escena vacía, textura de paleta guardada en disco y el material que la usa."""
    global MATERIAL
    bpy.ops.wm.read_factory_settings(use_empty=True)
    imagen = bpy.data.images.new("Paleta", LADO, LADO, alpha=False)
    pixeles = [0.0] * (LADO * LADO * 4)
    for i, (_, valor) in enumerate(PALETA):
        r, g, b = hex_rgb(valor)
        col, fila = i % COLUMNAS, i // COLUMNAS
        for y in range(fila * CELDA, (fila + 1) * CELDA):
            for x in range(col * CELDA, (col + 1) * CELDA):
                o = (y * LADO + x) * 4
                pixeles[o:o + 4] = [r, g, b, 1.0]
    imagen.pixels = pixeles
    imagen.filepath_raw = ruta_paleta
    imagen.file_format = "PNG"
    imagen.save()

    MATERIAL = bpy.data.materials.new("Paleta")
    MATERIAL.use_nodes = True
    nodos = MATERIAL.node_tree.nodes
    textura = nodos.new("ShaderNodeTexImage")
    textura.image = imagen
    textura.interpolation = "Closest"
    MATERIAL.node_tree.links.new(textura.outputs["Color"], nodos["Principled BSDF"].inputs["Base Color"])
    nodos.active = textura


def enlazar(malla, nombre):
    objeto = bpy.data.objects.new(nombre, malla)
    bpy.context.scene.collection.objects.link(objeto)
    return objeto


def activo(objeto):
    bpy.ops.object.select_all(action="DESELECT")
    objeto.select_set(True)
    bpy.context.view_layer.objects.active = objeto


def aplicar(objeto):
    """Aplica modificadores y transformaciones: la malla queda en coordenadas del mundo."""
    activo(objeto)
    for modificador in list(objeto.modifiers):
        bpy.ops.object.modifier_apply(modifier=modificador.name)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return objeto


def suave(objeto, si=True):
    for poligono in objeto.data.polygons:
        poligono.use_smooth = si
    return objeto


def pintar(objeto, color):
    """Todo el objeto de un color (o una función centro, normal -> color)."""
    malla = objeto.data
    # Mismo nombre que la capa de las primitivas: al unir piezas, Blender junta las capas por nombre.
    if not malla.uv_layers:
        malla.uv_layers.new(name="UVMap")
    capa = malla.uv_layers.active.data
    for poligono in malla.polygons:
        nombre = color(poligono.center, poligono.normal) if callable(color) else color
        u, v = uv_de(nombre)
        for indice in poligono.loop_indices:
            capa[indice].uv = (u, v)
    malla.materials.clear()
    malla.materials.append(MATERIAL)
    return objeto


def esfera(nombre, radio=1.0, segmentos=32, anillos=16, pos=(0, 0, 0), escala=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segmentos, ring_count=anillos, radius=radio, location=pos)
    objeto = bpy.context.active_object
    objeto.name = nombre
    objeto.scale = escala
    return aplicar(objeto)


def icoesfera(nombre, radio=1.0, divisiones=2, pos=(0, 0, 0), escala=(1, 1, 1)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=divisiones, radius=radio, location=pos)
    objeto = bpy.context.active_object
    objeto.name = nombre
    objeto.scale = escala
    return aplicar(objeto)


def cilindro(nombre, radio, alto, pos=(0, 0, 0), rot=(0, 0, 0), vertices=24, radio_arriba=None):
    if radio_arriba is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radio, depth=alto, location=pos, rotation=rot)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radio, radius2=radio_arriba, depth=alto,
                                        location=pos, rotation=rot)
    objeto = bpy.context.active_object
    objeto.name = nombre
    return aplicar(objeto)


def toro(nombre, mayor, menor, pos=(0, 0, 0), rot=(0, 0, 0), seg_mayor=48, seg_menor=16):
    bpy.ops.mesh.primitive_torus_add(major_radius=mayor, minor_radius=menor, major_segments=seg_mayor,
                                     minor_segments=seg_menor, location=pos, rotation=rot)
    objeto = bpy.context.active_object
    objeto.name = nombre
    return aplicar(objeto)


def caja(nombre, tam, pos=(0, 0, 0), rot=(0, 0, 0), bisel=0.0, segmentos=3):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos, rotation=rot)
    objeto = bpy.context.active_object
    objeto.name = nombre
    objeto.scale = tam
    aplicar(objeto)
    if bisel > 0:
        biselar(objeto, bisel, segmentos)
    return objeto


def prisma(nombre, contorno, grosor, eje="Y"):
    """Extruye un contorno 2D (x, z) a lo largo de Y, centrado. Admite contornos cóncavos."""
    bm = bmesh.new()
    vertices = [bm.verts.new((x, -grosor / 2, z)) for x, z in contorno]
    cara = bm.faces.new(vertices)
    extruido = bmesh.ops.extrude_face_region(bm, geom=[cara])
    nuevos = [e for e in extruido["geom"] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, vec=(0, grosor, 0), verts=nuevos)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    malla = bpy.data.meshes.new(nombre)
    bm.to_mesh(malla)
    bm.free()
    return enlazar(malla, nombre)


def biselar(objeto, ancho, segmentos=3, angulo=40):
    modificador = objeto.modifiers.new("Bisel", "BEVEL")
    modificador.width = ancho
    modificador.segments = segmentos
    modificador.limit_method = "ANGLE"
    modificador.angle_limit = math.radians(angulo)
    modificador.harden_normals = False
    return aplicar(objeto)


def subdividir(objeto, niveles=2):
    modificador = objeto.modifiers.new("Sub", "SUBSURF")
    modificador.levels = niveles
    modificador.render_levels = niveles
    return aplicar(objeto)


def triangular(objeto):
    modificador = objeto.modifiers.new("Tri", "TRIANGULATE")
    modificador.quad_method = "BEAUTY"
    modificador.ngon_method = "BEAUTY"
    return aplicar(objeto)


def deformar(objeto, fuerza=0.12, escala_ruido=1.6, semilla=0.0):
    """Abolla una malla con ruido suave: piedras y rocas que no parecen esferas."""
    for vertice in objeto.data.vertices:
        p = vertice.co
        n = noise.noise(Vector((p.x * escala_ruido + semilla, p.y * escala_ruido, p.z * escala_ruido)))
        vertice.co = p * (1 + fuerza * n)
    return objeto


def unir(partes, nombre):
    bpy.ops.object.select_all(action="DESELECT")
    for parte in partes:
        parte.select_set(True)
    bpy.context.view_layer.objects.active = partes[0]
    bpy.ops.object.join()
    objeto = bpy.context.view_layer.objects.active
    objeto.name = nombre
    objeto.data.name = nombre
    activo(objeto)
    bpy.ops.object.origin_set(type="ORIGIN_GEOMETRY", center="BOUNDS")
    objeto.location = (0, 0, 0)
    return objeto


def exportar(objeto, carpeta, nombre=None):
    """FBX para Unity: Y arriba, escala 1, sin hojas de huesos ni texturas incrustadas."""
    activo(objeto)
    ruta = os.path.join(carpeta, (nombre or objeto.name) + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=ruta, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", use_mesh_modifiers=True, path_mode="STRIP", embed_textures=False,
        add_leaf_bones=False)
    return ruta


def previa(objetos, ruta, columnas=5, separacion=3.0, desde="frente"):
    """Render rápido en Workbench con los colores de la paleta, para revisar sin Unity."""
    escena = bpy.context.scene
    for i, objeto in enumerate(objetos):
        tam = max(objeto.dimensions)
        objeto.scale = [2.0 / tam] * 3 if tam > 0 else (1, 1, 1)
        objeto.location = ((i % columnas) * separacion, 0, -(i // columnas) * separacion)
    filas = (len(objetos) + columnas - 1) // columnas
    ancho = (min(len(objetos), columnas) - 1) * separacion
    alto = (filas - 1) * separacion
    datos = bpy.data.cameras.new("Previa")
    datos.type = "ORTHO"
    datos.ortho_scale = max(ancho, alto * 16 / 9) + separacion
    camara = bpy.data.objects.new("Previa", datos)
    escena.collection.objects.link(camara)
    y = -20 if desde == "frente" else 20
    camara.location = (ancho / 2, y, -alto / 2)
    camara.rotation_euler = (math.radians(90), 0, 0 if desde == "frente" else math.radians(180))
    escena.camera = camara
    escena.render.engine = "BLENDER_WORKBENCH"
    escena.display.shading.light = "STUDIO"
    escena.display.shading.color_type = "TEXTURE"
    escena.display.shading.show_shadows = True
    escena.display.shading.show_cavity = False
    escena.render.resolution_x = 1600
    escena.render.resolution_y = 900
    escena.render.filepath = ruta
    escena.world = escena.world or bpy.data.worlds.new("Mundo")
    bpy.ops.render.render(write_still=True)
