# Piezas de juego de MoviMente: lo que el niño mira y atrapa, corta o sigue.
# Uso: blender -b --factory-startup --python piezas.py -- <carpeta Modelos> <Paleta.png> <carpeta previas>
# Reglas (docs/ux/sistema-visual.md): se distinguen a 3 m por silueta y color, nada amenazante,
# formas redondeadas; la flecha apunta a +Y en Unity (+Z aquí); el pez de Equilibrio mira a +Y.
import math
import os
import random
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import comun as c  # noqa: E402

args = sys.argv[sys.argv.index("--") + 1:]
MODELOS, PALETA_PNG, PREVIAS = args[0], args[1], args[2]
random.seed(7)
c.preparar(PALETA_PNG)


def naranja():
    cuerpo = c.suave(c.esfera("cuerpo", 1.0, 32, 18, escala=(1, 1, 0.93)))
    c.pintar(cuerpo, "naranja")
    caliz = c.suave(c.esfera("caliz", 0.2, 12, 6, pos=(0, 0, 0.9), escala=(1, 1, 0.35)))
    c.pintar(caliz, "hoja_osc")
    tallo = c.suave(c.cilindro("tallo", 0.055, 0.28, pos=(0.02, 0, 1.03), rot=(0, math.radians(12), 0), vertices=10))
    c.pintar(tallo, "tallo")
    hoja = c.suave(c.esfera("hoja", 1.0, 16, 8, escala=(0.5, 0.2, 0.05)))
    hoja.rotation_euler = (math.radians(15), math.radians(-28), math.radians(10))
    hoja.location = (0.42, 0.05, 1.05)
    c.pintar(c.aplicar(hoja), "hoja")
    return c.unir([cuerpo, caliz, tallo, hoja], "Naranja")


def uvas():
    partes = []
    filas = [(4, 0.62), (4, 0.3), (3, -0.02), (3, -0.32), (2, -0.6), (1, -0.86)]
    for fila, (cuantas, z) in enumerate(filas):
        radio_fila = 0.13 * cuantas + 0.05
        for i in range(cuantas):
            angulo = 2 * math.pi * i / cuantas + fila * 0.6
            x = radio_fila * math.cos(angulo)
            y = radio_fila * math.sin(angulo)
            grano = c.suave(c.esfera("grano", 0.3, 16, 10, pos=(x, y, z + random.uniform(-0.03, 0.03))))
            c.pintar(grano, "uva" if (i + fila) % 3 else "uva_osc")
            partes.append(grano)
    tallo = c.suave(c.cilindro("tallo", 0.06, 0.45, pos=(0, 0, 1.05), rot=(0, math.radians(-10), 0), vertices=10))
    c.pintar(tallo, "tallo")
    partes.append(tallo)
    for i, giro in enumerate((-35, 0, 35)):
        lobulo = c.suave(c.esfera("hoja", 1.0, 16, 8, escala=(0.32, 0.22, 0.05)))
        lobulo.rotation_euler = (math.radians(70), 0, math.radians(giro))
        lobulo.location = (0.35 + 0.18 * math.sin(math.radians(giro)), 0.0, 1.0 + 0.12 * math.cos(math.radians(giro)))
        c.pintar(c.aplicar(lobulo), "hoja")
        partes.append(lobulo)
    return c.unir(partes, "Uvas")


def ojo(x, y, z, radio, lado):
    blanco = c.suave(c.esfera("ojo", radio, 16, 10, pos=(x, y, z)))
    c.pintar(blanco, "blanco")
    pupila = c.suave(c.esfera("pupila", radio * 0.55, 12, 8, pos=(x + radio * 0.25, y + lado * radio * 0.6, z + radio * 0.1)))
    c.pintar(pupila, "negro")
    brillo = c.suave(c.esfera("brillo", radio * 0.18, 8, 6, pos=(x + radio * 0.42, y + lado * radio * 0.95, z + radio * 0.35)))
    c.pintar(brillo, "blanco")
    return [blanco, pupila, brillo]


def pez_lateral():
    """Pez de caricatura de perfil (Atrapa y Corta): largo en X, cabeza hacia +X."""
    cuerpo = c.esfera("cuerpo", 1.0, 32, 18, escala=(1.0, 0.42, 0.62))
    for v in cuerpo.data.vertices:
        if v.co.x < 0:
            k = 1 + v.co.x * 0.45
            v.co.y *= k
            v.co.z *= k
    c.suave(cuerpo)
    c.pintar(cuerpo, lambda centro, normal: "vientre" if centro.z < -0.18 else "pez")
    cola = c.prisma("cola", [(0.15, 0.0), (-0.5, 0.62), (-0.36, 0.0), (-0.5, -0.62)], 0.1)
    cola.location = (-0.88, 0, 0)
    c.subdividir(c.biselar(c.aplicar(cola), 0.03, 2), 1)
    c.pintar(c.suave(cola), "pez_osc")
    dorsal = c.prisma("dorsal", [(0.3, 0.0), (-0.4, 0.0), (-0.28, 0.36), (0.12, 0.3)], 0.08)
    dorsal.location = (0, 0, 0.42)
    c.subdividir(c.biselar(c.aplicar(dorsal), 0.02, 2), 1)
    c.pintar(c.suave(dorsal), "pez_osc")
    partes = [cuerpo, cola, dorsal]
    for lado in (-1, 1):
        aleta = c.suave(c.esfera("aleta", 1.0, 12, 8, escala=(0.26, 0.05, 0.14)))
        aleta.rotation_euler = (0, math.radians(30), math.radians(-20 * lado))
        aleta.location = (0.05, lado * 0.36, -0.18)
        c.pintar(c.aplicar(aleta), "pez_osc")
        partes.append(aleta)
        partes += ojo(0.55, lado * 0.27, 0.14, 0.17, lado)
    return c.unir(partes, "PezCaricatura")


def pez_arriba():
    """Pez visto desde arriba (Equilibrio): mira a +Z (+Y en Unity), simétrico de los dos lados."""
    cuerpo = c.esfera("cuerpo", 1.0, 32, 18, escala=(0.42, 0.3, 0.85))
    for v in cuerpo.data.vertices:
        if v.co.z < 0:
            k = 1 + v.co.z * 0.55
            v.co.x *= k
            v.co.y *= k
    c.suave(cuerpo)
    c.pintar(cuerpo, lambda centro, normal: "pez_osc" if abs(normal.y) > 0.8 and abs(centro.x) < 0.12 else "pez")
    # La cola se abre en abanico hacia los costados: desde arriba se lee como pez.
    cola = c.prisma("cola", [(0.0, 0.12), (0.5, -0.45), (0.0, -0.3), (-0.5, -0.45)], 0.08)
    cola.location = (0, 0, -0.78)
    c.subdividir(c.biselar(c.aplicar(cola), 0.02, 2), 1)
    c.pintar(c.suave(cola), "pez_osc")
    partes = [cuerpo, cola]
    for lado in (-1, 1):
        aleta = c.suave(c.esfera("aleta", 1.0, 12, 8, escala=(0.28, 0.05, 0.14)))
        aleta.rotation_euler = (0, math.radians(-35 * lado), 0)
        aleta.location = (lado * 0.42, 0, 0.05)
        c.pintar(c.aplicar(aleta), "pez_osc")
        partes.append(aleta)
        for cara in (-1, 1):
            blanco = c.suave(c.esfera("ojo", 0.13, 12, 8, pos=(lado * 0.24, cara * 0.16, 0.48)))
            c.pintar(blanco, "blanco")
            pupila = c.suave(c.esfera("pupila", 0.075, 10, 6, pos=(lado * 0.27, cara * 0.24, 0.5)))
            c.pintar(pupila, "negro")
            partes += [blanco, pupila]
    return c.unir(partes, "PezArriba")


def canasta():
    """Canasta de mimbre: tejido en damero, borde trenzado y una placa con huella."""
    import bmesh
    import bpy
    bm = bmesh.new()
    anillos, segmentos = 7, 32
    alto, r_abajo, r_arriba = 0.95, 0.72, 0.95
    filas = []
    for k in range(anillos):
        z = -alto / 2 + alto * k / (anillos - 1)
        r = r_abajo + (r_arriba - r_abajo) * k / (anillos - 1)
        filas.append([bm.verts.new((r * math.cos(2 * math.pi * s / segmentos), r * math.sin(2 * math.pi * s / segmentos), z))
                      for s in range(segmentos)])
    for k in range(anillos - 1):
        for s in range(segmentos):
            bm.faces.new((filas[k][s], filas[k][(s + 1) % segmentos], filas[k + 1][(s + 1) % segmentos], filas[k + 1][s]))
    bm.faces.new(list(reversed(filas[0])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    malla = bpy.data.meshes.new("cesto")
    bm.to_mesh(malla)
    bm.free()
    cesto = c.enlazar(malla, "cesto")
    solido = cesto.modifiers.new("Grosor", "SOLIDIFY")
    solido.thickness = 0.07
    c.aplicar(cesto)

    def tejido(centro, normal):
        radial = math.hypot(centro.x, centro.y)
        r_pared = r_abajo + (r_arriba - r_abajo) * (centro.z + alto / 2) / alto
        if centro.z < -alto / 2 + 0.02 or radial < r_pared - 0.03:
            return "mimbre_osc"
        banda = int((centro.z + alto / 2) / (alto / (anillos - 1)))
        sector = int(((math.atan2(centro.y, centro.x) + math.pi) / (2 * math.pi)) * segmentos / 2)
        return "mimbre" if (banda + sector) % 2 == 0 else "mimbre_osc"

    c.pintar(cesto, tejido)
    borde = c.suave(c.toro("borde", r_arriba + 0.02, 0.085, pos=(0, 0, alto / 2), seg_mayor=48, seg_menor=12))
    c.pintar(borde, "mimbre_borde")
    base = c.suave(c.toro("base", r_abajo + 0.01, 0.05, pos=(0, 0, -alto / 2), seg_mayor=40, seg_menor=8))
    c.pintar(base, "mimbre_borde")
    partes = [cesto, borde, base]
    inclinacion = math.atan2(r_arriba - r_abajo, alto)
    for lado in (-1, 1):
        y = lado * (r_abajo + r_arriba) / 2 + lado * 0.02
        placa = c.suave(c.cilindro("placa", 0.24, 0.05, pos=(0, y, 0), rot=(math.radians(90) - lado * inclinacion, 0, 0), vertices=24))
        c.pintar(placa, "crema")
        partes.append(placa)
        frente = y + lado * 0.04
        almohadilla = c.suave(c.esfera("huella", 0.085, 12, 8, pos=(0, frente, -0.05), escala=(1.15, 0.5, 0.9)))
        c.pintar(almohadilla, "mimbre_borde")
        partes.append(almohadilla)
        for dx, dz in ((-0.11, 0.07), (-0.04, 0.12), (0.04, 0.12), (0.11, 0.07)):
            dedo = c.suave(c.esfera("dedo", 0.038, 10, 6, pos=(dx, frente, dz), escala=(1, 0.5, 1.1)))
            c.pintar(dedo, "mimbre_borde")
            partes.append(dedo)
    return c.unir(partes, "CanastaMimbre")


def piedra():
    """Lo que no se corta: una roca redondeada y facetada, gris cálido, sin puntas."""
    roca = c.icoesfera("roca", 1.0, 2, escala=(1.12, 0.95, 0.86))
    c.deformar(roca, 0.14, 1.3, 3.0)
    c.pintar(c.suave(roca, False), lambda centro, normal: "piedra" if normal.z > -0.2 else "piedra_osc")
    return c.unir([roca], "PiedraRedonda")


def flecha():
    """Flecha gruesa y redondeada, blanca, apuntando a +Z (+Y en Unity)."""
    contorno = [(-0.22, -0.78), (0.22, -0.78), (0.22, 0.02), (0.58, 0.02), (0.0, 0.8), (-0.58, 0.02), (-0.22, 0.02)]
    pieza = c.prisma("flecha", contorno, 0.26)
    c.biselar(pieza, 0.07, 4, 30)
    c.triangular(pieza)
    c.pintar(c.suave(pieza), "blanco")
    return c.unir([pieza], "FlechaRedonda")


def placa():
    """Placa de botón redondeada (1 x 1 x 0.3): la vista la tiñe con el color de la dirección."""
    pieza = c.caja("placa", (1.0, 0.3, 1.0), bisel=0.16, segmentos=5)
    c.pintar(c.suave(pieza), "blanco")
    return c.unir([pieza], "PlacaRedonda")


def giro():
    """Botón del swing: flecha circular blanca, mirando a la cámara."""
    import bmesh
    anillo = c.toro("arco", 0.55, 0.11, rot=(math.radians(90), 0, 0), seg_mayor=48, seg_menor=12)
    bm = bmesh.new()
    bm.from_mesh(anillo.data)
    fuera = [v for v in bm.verts if -0.35 < math.atan2(v.co.z, v.co.x) < 0.55]
    bmesh.ops.delete(bm, geom=fuera, context="VERTS")
    bm.to_mesh(anillo.data)
    bm.free()
    c.pintar(c.suave(anillo), "blanco")
    angulo = 0.62
    punta = c.prisma("punta", [(-0.3, 0.0), (0.3, 0.0), (0.0, 0.4)], 0.22)
    punta.rotation_euler = (0, -angulo + math.radians(180), 0)
    punta.location = (0.55 * math.cos(angulo), 0, 0.55 * math.sin(angulo))
    c.biselar(c.aplicar(punta), 0.04, 3, 30)
    c.triangular(punta)
    c.pintar(c.suave(punta), "blanco")
    return c.unir([anillo, punta], "GiroRedondo")


def gema():
    """Gema guía: talla brillante vista de costado, corona arriba (+Y en Unity)."""
    import bmesh
    import bpy
    bm = bmesh.new()
    lados = 8
    mesa = [bm.verts.new((0.36 * math.cos(2 * math.pi * i / lados), 0.36 * math.sin(2 * math.pi * i / lados), 0.32)) for i in range(lados)]
    cintura = [bm.verts.new((0.62 * math.cos(2 * math.pi * (i + 0.5) / lados), 0.62 * math.sin(2 * math.pi * (i + 0.5) / lados), 0.04)) for i in range(lados)]
    punta = bm.verts.new((0, 0, -0.7))
    bm.faces.new(mesa)
    for i in range(lados):
        j = (i + 1) % lados
        bm.faces.new((mesa[i], cintura[i], mesa[j]))
        bm.faces.new((mesa[j], cintura[i], cintura[j]))
        bm.faces.new((cintura[i], punta, cintura[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    malla = bpy.data.meshes.new("gema")
    bm.to_mesh(malla)
    bm.free()
    piedra_preciosa = c.enlazar(malla, "gema")
    c.pintar(c.suave(piedra_preciosa, False), lambda centro, normal: "cristal" if centro.z > 0.0 else "cristal_osc")
    return c.unir([piedra_preciosa], "GemaGuia")


def aro():
    """Aro dorado que marca cada borde de la abertura, de frente a la cámara."""
    anillo = c.suave(c.toro("aro", 0.5, 0.14, rot=(math.radians(90), 0, 0), seg_mayor=40, seg_menor=14))
    c.pintar(anillo, "oro")
    return c.unir([anillo], "AroDorado")


hechos = [naranja(), uvas(), pez_lateral(), canasta(), piedra(), flecha(), placa(), giro(), gema(), aro(), pez_arriba()]
for modelo in hechos:
    c.exportar(modelo, MODELOS)
c.previa(hechos, os.path.join(PREVIAS, "piezas-frente.png"), columnas=6)
c.previa(hechos, os.path.join(PREVIAS, "piezas-atras.png"), columnas=6, desde="atras")
print("LISTO", [m.name for m in hechos])
