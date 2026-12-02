# Kit de ambiente de MoviMente: árboles, cercas, templo, jardín y arrecife, todo quieto.
# Uso: blender -b --factory-startup --python ambiente.py -- <carpeta Modelos> <Paleta.png> <carpeta previas>
# Cada pieza tiene la base en el origen (se apoya en el suelo) y su frente hacia +Y aquí, que en
# Unity mira a la cámara. Las del arrecife se arman "de pie" y en Unity se giran para verse desde arriba.
# Reglas (RNF-05): nada con forma de pieza de juego (sin frutas, peces, aros ni estrellas) y colores
# apagados que no repiten el tono de ninguna pieza.
import math
import os
import random
import sys

import bpy

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import comun as c  # noqa: E402

args = sys.argv[sys.argv.index("--") + 1:]
MODELOS, PALETA_PNG, PREVIAS = args[0], args[1], args[2]
random.seed(11)
c.preparar(PALETA_PNG)


def juntar(partes, nombre):
    """Une las partes sin mover el origen: queda en el suelo, donde se armó la pieza."""
    bpy.ops.object.select_all(action="DESELECT")
    for parte in partes:
        parte.select_set(True)
    bpy.context.view_layer.objects.active = partes[0]
    if len(partes) > 1:
        bpy.ops.object.join()
    objeto = bpy.context.view_layer.objects.active
    objeto.name = nombre
    objeto.data.name = nombre
    return objeto


def por_altura(claro, oscuro, corte=-0.3):
    """Caras que miran hacia abajo, más oscuras: da volumen sin depender solo de la luz."""
    return lambda centro, normal: oscuro if normal.z < corte else claro


def copa(centro, radio, claro, oscuro, semilla):
    bola = c.esfera("copa", radio, 20, 12, pos=centro)
    c.deformar(bola, 0.07, 1.1, semilla)
    c.pintar(c.suave(bola), por_altura(claro, oscuro))
    return bola


def arbol(nombre, claro, oscuro, tronco="tronco", alto_tronco=1.5, semilla=0.0):
    """Árbol de copa redonda: tronco corto y tres o cuatro bolas que se funden."""
    palo = c.suave(c.cilindro("tronco", 0.2, alto_tronco, pos=(0, 0, alto_tronco / 2), vertices=12, radio_arriba=0.12))
    c.pintar(palo, tronco)
    z = alto_tronco + 0.7
    partes = [palo,
              copa((0, 0, z + 0.25), 1.1, claro, oscuro, semilla),
              copa((-0.75, 0.15, z - 0.1), 0.75, claro, oscuro, semilla + 1),
              copa((0.75, -0.1, z - 0.05), 0.8, claro, oscuro, semilla + 2),
              copa((0.1, 0.55, z - 0.25), 0.7, claro, oscuro, semilla + 3)]
    return juntar(partes, nombre)


def arbusto():
    partes = [copa((0, 0, 0.35), 0.55, "copa", "copa_osc", 4.0),
              copa((-0.5, 0.1, 0.25), 0.4, "copa", "copa_osc", 5.0),
              copa((0.5, -0.05, 0.28), 0.42, "copa", "copa_osc", 6.0)]
    return juntar(partes, "Arbusto")


def flores():
    """Mata de flores rosas y blancas (sin morado ni naranja: no se confunden con uvas ni naranjas)."""
    partes = []
    for i in range(7):
        angulo = 2 * math.pi * i / 7 + random.uniform(-0.3, 0.3)
        r = 0.12 + 0.22 * (i % 3) / 2
        x, y = r * math.cos(angulo), r * math.sin(angulo)
        alto = random.uniform(0.3, 0.5)
        tallo = c.cilindro("tallo", 0.018, alto, pos=(x, y, alto / 2), vertices=6)
        c.pintar(tallo, "hoja_osc")
        petalo = "rosa" if i % 2 == 0 else "crema"
        partes.append(tallo)
        for k in range(5):
            a = 2 * math.pi * k / 5
            hoja = c.suave(c.esfera("petalo", 0.06, 10, 6, pos=(x + 0.07 * math.cos(a), y + 0.07 * math.sin(a), alto),
                                    escala=(1, 1, 0.45)))
            c.pintar(hoja, petalo)
            partes.append(hoja)
        centro = c.suave(c.esfera("centro", 0.04, 8, 6, pos=(x, y, alto + 0.02)))
        c.pintar(centro, "amarillo")
        partes.append(centro)
    for k in range(4):
        a = 2 * math.pi * k / 4 + 0.4
        hoja = c.suave(c.esfera("hoja", 1.0, 12, 6, escala=(0.22, 0.08, 0.04)))
        hoja.rotation_euler = (0, math.radians(-25), a)
        hoja.location = (0.16 * math.cos(a), 0.16 * math.sin(a), 0.05)
        c.pintar(c.aplicar(hoja), "hoja")
        partes.append(hoja)
    return juntar(partes, "Flores")


def roca(nombre="Roca", claro="roca", oscuro="roca_osc", semilla=8.0):
    piedra = c.icoesfera("roca", 0.6, 2, pos=(0, 0, 0.25), escala=(1.25, 1.0, 0.7))
    c.deformar(piedra, 0.2, 1.4, semilla)
    c.pintar(c.suave(piedra, False), por_altura(claro, oscuro, -0.1))
    return juntar([piedra], nombre)


def cerca():
    """Tramo de cerca blanca de 3 m, de puntas redondeadas."""
    partes = []
    for x in (-1.5, 1.5):
        poste = c.caja("poste", (0.16, 0.16, 1.05), pos=(x, 0, 0.525), bisel=0.03, segmentos=2)
        c.pintar(poste, "marmol_osc")
        partes.append(poste)
    for z in (0.35, 0.72):
        riel = c.caja("riel", (3.0, 0.06, 0.1), pos=(0, -0.04, z), bisel=0.015, segmentos=1)
        c.pintar(riel, "marmol_osc")
        partes.append(riel)
    for i in range(9):
        x = -1.2 + i * 0.3
        tabla = c.caja("tabla", (0.13, 0.05, 0.92), pos=(x, 0.02, 0.46), bisel=0.05, segmentos=3)
        c.pintar(tabla, "marmol")
        partes.append(tabla)
    return juntar(partes, "Cerca")


def colina():
    loma = c.esfera("loma", 1.0, 32, 16, escala=(5.0, 3.0, 1.7))
    c.deformar(loma, 0.05, 0.8, 12.0)
    c.pintar(c.suave(loma), por_altura("colina", "colina_osc", 0.35))
    return juntar([loma], "Colina")


def columna():
    """Columna de mármol: basa, fuste con éntasis y capitel. 4,2 m."""
    partes = []
    basa = c.caja("basa", (1.0, 1.0, 0.25), pos=(0, 0, 0.125), bisel=0.04, segmentos=2)
    c.pintar(basa, "marmol_osc")
    toro_bajo = c.suave(c.toro("toro", 0.4, 0.08, pos=(0, 0, 0.3), seg_mayor=32, seg_menor=8))
    c.pintar(toro_bajo, "marmol_osc")
    fuste = c.cilindro("fuste", 0.36, 3.4, pos=(0, 0, 2.0), vertices=24, radio_arriba=0.3)
    # Estrías: caras alternadas un poco más oscuras, se leen como acanalado a la distancia.
    c.pintar(c.suave(fuste), lambda centro, normal: "marmol" if int((math.atan2(centro.y, centro.x) + math.pi) / (math.pi / 12)) % 2 else "marmol_osc")
    toro_alto = c.suave(c.toro("toro", 0.34, 0.07, pos=(0, 0, 3.72), seg_mayor=32, seg_menor=8))
    c.pintar(toro_alto, "marmol_osc")
    equino = c.suave(c.cilindro("equino", 0.36, 0.18, pos=(0, 0, 3.86), vertices=24, radio_arriba=0.5))
    c.pintar(equino, "marmol")
    abaco = c.caja("abaco", (1.05, 1.05, 0.2), pos=(0, 0, 4.05), bisel=0.04, segmentos=2)
    c.pintar(abaco, "marmol_osc")
    partes += [basa, toro_bajo, fuste, toro_alto, equino, abaco]
    return juntar(partes, "Columna")


def fronton(ancho=9.6):
    """Dintel con frontón triangular, de frente a la cámara."""
    viga = c.caja("viga", (ancho, 1.1, 0.7), pos=(0, 0, 0.35), bisel=0.05, segmentos=2)
    c.pintar(viga, por_altura("marmol", "marmol_osc", -0.5))
    friso = c.caja("friso", (ancho - 0.3, 1.0, 0.08), pos=(0, 0.06, 0.76), bisel=0.02, segmentos=1)
    c.pintar(friso, "marmol_osc")
    triangulo = c.prisma("triangulo", [(-ancho / 2 + 0.1, 0.0), (ancho / 2 - 0.1, 0.0), (0.0, 1.3)], 0.9)
    triangulo.location = (0, 0, 0.8)
    c.biselar(c.aplicar(triangulo), 0.05, 2, 30)
    c.pintar(triangulo, "marmol")
    return juntar([viga, friso, triangulo], "Fronton")


def plataforma():
    """Plataforma circular de piedra en dos gradas."""
    baja = c.cilindro("grada", 4.4, 0.35, pos=(0, 0, 0.175), vertices=48)
    c.biselar(baja, 0.06, 2, 30)
    c.pintar(c.suave(baja), por_altura("marmol_osc", "roca", 0.5))
    alta = c.cilindro("grada", 3.8, 0.35, pos=(0, 0, 0.525), vertices=48)
    c.biselar(alta, 0.06, 2, 30)
    c.pintar(c.suave(alta), lambda centro, normal: "marmol" if normal.z > 0.5 else "marmol_osc")
    anillo = c.suave(c.toro("anillo", 3.0, 0.06, pos=(0, 0, 0.7), seg_mayor=64, seg_menor=6))
    c.pintar(anillo, "marmol_osc")
    return juntar([baja, alta, anillo], "Plataforma")


def pagoda():
    """Pagoda de tres pisos, quieta: cuerpo crema, tejado terracota de aleros anchos."""
    partes = []
    zocalo = c.caja("zocalo", (2.6, 2.6, 0.35), pos=(0, 0, 0.175), bisel=0.04, segmentos=2)
    c.pintar(zocalo, "marmol_osc")
    partes.append(zocalo)
    z = 0.35
    for piso in range(3):
        ancho = 1.9 - 0.42 * piso
        alto = 0.95 - 0.12 * piso
        cuerpo = c.caja("cuerpo", (ancho, ancho, alto), pos=(0, 0, z + alto / 2), bisel=0.03, segmentos=1)
        c.pintar(cuerpo, "crema")
        puerta = c.caja("puerta", (ancho * 0.32, 0.06, alto * 0.62), pos=(0, ancho / 2 + 0.01, z + alto * 0.31), bisel=0.02, segmentos=1)
        c.pintar(puerta, "madera_osc")
        partes += [cuerpo, puerta]
        z += alto
        diagonal = math.sqrt(2) / 2
        tejado = c.cilindro("tejado", (ancho / 2 + 0.55) / diagonal, 0.42, pos=(0, 0, z + 0.21),
                            rot=(0, 0, math.radians(45)), vertices=4, radio_arriba=(ancho / 2 - 0.05) / diagonal)
        c.biselar(tejado, 0.05, 2, 30)
        c.pintar(tejado, por_altura("teja", "teja_osc", -0.2))
        partes.append(tejado)
        z += 0.42
    remate = c.suave(c.cilindro("remate", 0.06, 0.6, pos=(0, 0, z + 0.3), vertices=8))
    c.pintar(remate, "teja_osc")
    bola = c.suave(c.esfera("bola", 0.12, 10, 6, pos=(0, 0, z + 0.62)))
    c.pintar(bola, "teja_osc")
    partes += [remate, bola]
    return juntar(partes, "Pagoda")


def terraza(ancho=14.0, fondo=2.4):
    """Piso de tablones y baranda baja en el borde de adelante (+Y), para el primer plano de Corta."""
    partes = []
    n = int(fondo / 0.3)
    for i in range(n):
        y = -fondo / 2 + 0.15 + i * 0.3
        tablon = c.caja("tablon", (ancho, 0.27, 0.1), pos=(0, y, -0.05), bisel=0.02, segmentos=1)
        c.pintar(tablon, "madera" if i % 2 else "madera_osc")
        partes.append(tablon)
    borde = fondo / 2 - 0.1
    for k in range(8):
        x = -ancho / 2 + 0.3 + k * (ancho - 0.6) / 7
        poste = c.caja("poste", (0.16, 0.16, 0.85), pos=(x, borde, 0.425), bisel=0.03, segmentos=2)
        c.pintar(poste, "madera_osc")
        partes.append(poste)
    for z, alto in ((0.82, 0.12), (0.45, 0.07)):
        riel = c.caja("riel", (ancho, 0.12, alto), pos=(0, borde, z), bisel=0.03, segmentos=2)
        c.pintar(riel, "madera")
        partes.append(riel)
    return juntar(partes, "Terraza")


# --- Arrecife: se arma de pie (Z arriba) y en Unity se gira para verse desde arriba. ---

def coral_rama(nombre, claro, oscuro, semilla):
    """Coral de ramas abiertas hacia los costados: desde arriba se lee como un arbusto de ramas."""
    rng = random.Random(semilla)
    base = c.suave(c.esfera("base", 0.32, 14, 8, pos=(0, 0, 0.12), escala=(1, 1, 0.6)))
    c.pintar(base, oscuro)
    partes = [base]
    ramas = 7
    for i in range(ramas):
        a = 2 * math.pi * i / ramas + rng.uniform(-0.25, 0.25)
        caida = math.radians(rng.uniform(45, 65))
        largo = rng.uniform(0.6, 0.9)
        dx, dy, dz = math.sin(caida) * math.cos(a), math.sin(caida) * math.sin(a), math.cos(caida)
        medio = (dx * largo / 2, dy * largo / 2, 0.15 + dz * largo / 2)
        rama = c.cilindro("rama", 0.09, largo, pos=medio, vertices=10, radio_arriba=0.07,
                          rot=(0, caida, a))
        c.pintar(c.suave(rama), claro)
        punta = c.suave(c.esfera("punta", 0.1, 10, 6, pos=(dx * largo, dy * largo, 0.15 + dz * largo)))
        c.pintar(punta, oscuro)
        partes += [rama, punta]
    return juntar(partes, nombre)


def coral_cerebro(nombre, claro, oscuro, semilla):
    """Coral redondo con surcos: desde arriba, un círculo de anillos suaves."""
    domo = c.esfera("domo", 0.7, 28, 14, pos=(0, 0, 0.0), escala=(1, 0.9, 0.7))
    c.deformar(domo, 0.04, 2.0, semilla)
    # Anillos por altura: desde arriba se ven concéntricos.
    c.pintar(c.suave(domo), lambda centro, normal: claro if int((centro.z + 1) / 0.09) % 2 else oscuro)
    return juntar([domo], nombre)


def alga():
    """Tres hojas largas que se abren en el suelo, quietas: desde arriba, una planta."""
    partes = []
    contorno = [(0.0, 0.0), (0.12, 0.35), (0.1, 0.75), (0.0, 1.05), (-0.1, 0.75), (-0.12, 0.35)]
    for i, giro in enumerate((-40, 5, 50)):
        hoja = c.prisma("hoja", contorno, 0.05)
        c.biselar(hoja, 0.02, 2, 30)
        hoja.rotation_euler = (math.radians(70), 0, math.radians(giro + 180))
        hoja.location = (0, 0, 0.05)
        c.aplicar(hoja)
        c.pintar(c.suave(hoja), "alga" if i % 2 == 0 else "alga_osc")
        partes.append(hoja)
    return juntar(partes, "Alga")


def banco_arena():
    """Banco de arena bajo y ondulado, para los bordes del arrecife."""
    loma = c.esfera("banco", 1.0, 32, 14, escala=(2.6, 1.6, 0.45))
    c.deformar(loma, 0.1, 1.2, 21.0)
    c.pintar(c.suave(loma), por_altura("arena", "arena_osc", 0.55))
    return juntar([loma], "BancoArena")


hechos = [
    arbol("ArbolRedondo", "copa", "copa_osc", semilla=1.0),
    arbol("Cerezo", "rosa", "rosa_osc", tronco="tallo", alto_tronco=1.3, semilla=2.0),
    arbusto(), flores(), roca(), cerca(), colina(), columna(), fronton(), plataforma(), pagoda(), terraza(),
    coral_rama("CoralRama", "coral", "coral_osc", 3), coral_rama("CoralRamaLila", "lila", "lila_osc", 4),
    coral_cerebro("CoralCerebro", "arena", "arena_osc", 5.0), coral_cerebro("CoralCerebroLila", "lila", "lila_osc", 6.0),
    alga(), roca("RocaArrecife", "roca", "roca_osc", 13.0), banco_arena(),
]
for modelo in hechos:
    c.exportar(modelo, MODELOS)
c.previa(hechos, os.path.join(PREVIAS, "ambiente-atras.png"), columnas=7, separacion=3.2, desde="atras")
print("LISTO", [m.name for m in hechos])
