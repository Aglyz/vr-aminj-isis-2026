"""
Génère par script les modèles 3D low poly de la grenouille de dissection et de ses organes,
puis les exporte en FBX dans Assets/_Projet/Models/Grenouille/.

Usage (Blender 4.x ou 5.x, sans interface) :
    blender --background --python Outils/Blender/generer_grenouille.py
ou avec le module Python bpy (pip install bpy) :
    python Outils/Blender/generer_grenouille.py [--rendus DOSSIER]

Toutes les cotes sont écrites dans le repère local Unity des objets de DissectionSceneBuilder.cs
(mètres, Y vers le haut, +Z vers la tête, +X à droite de la table), à l'échelle x3 du jeu.
Chaque pièce est centrée sur l'origine de l'objet Unity qu'elle remplace : Corps, Cavite,
Patte_*, Peau des rabats, Coeur, Poumon_G, Poumon_D, Foie, Estomac, Intestin.

La grenouille est sur le dos (face ventrale vers le haut), comme pour une vraie dissection.
Style : stylisé, couleurs franches, non gore. Budget : environ 6 000 triangles en tout.
"""

import math
import os
import sys

import bpy
import bmesh

RACINE = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SORTIE = os.path.join(RACINE, "Assets", "_Projet", "Models", "Grenouille")

# Couleurs de rendu (les vrais matériaux restent ceux de la scène Unity)
COULEURS = {
    "Peau": (0.35, 0.6, 0.25),
    "Ventre": (0.86, 0.85, 0.66),
    "Oeil": (0.78, 0.58, 0.16),
    "Pupille": (0.02, 0.02, 0.02),
    "Gorge": (0.9, 0.86, 0.55),
    "Tache": (0.12, 0.25, 0.1),
    "Flanc": (0.6, 0.72, 0.45),
    "Cavite": (0.55, 0.3, 0.3),
    "Coeur": (0.8, 0.1, 0.15),
    "Poumon": (0.95, 0.6, 0.65),
    "Foie": (0.45, 0.2, 0.12),
    "Estomac": (0.9, 0.8, 0.6),
    "Intestin": (0.95, 0.85, 0.45),
    "Vesicule": (0.25, 0.55, 0.2),
    "CorpsGras": (0.98, 0.72, 0.25),
    "Rein": (0.45, 0.1, 0.1),
    "Oreillette": (0.45, 0.05, 0.12),
    "Bulbe": (0.95, 0.55, 0.6),
    "Mesentere": (0.96, 0.82, 0.78),
    "Pylore": (0.85, 0.6, 0.45),
    "Rate": (0.55, 0.08, 0.2),
    "Pancreas": (0.97, 0.88, 0.75),
    "Section": (0.4, 0.04, 0.08),
    "Larynx": (0.93, 0.72, 0.72),
    "Vessie": (0.95, 0.92, 0.7),
    "Muscle": (0.62, 0.18, 0.2),
    "Os": (0.93, 0.9, 0.8),
    "Repere": (0.9, 0.15, 0.15),
}


# ---------------------------------------------------------------------------------------------
# Petite géométrie maison (repère Unity), sans dépendance externe
# ---------------------------------------------------------------------------------------------

def add(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def mul(a, s): return (a[0] * s, a[1] * s, a[2] * s)
def dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def norm(a):
    l = math.sqrt(dot(a, a)) or 1.0
    return (a[0] / l, a[1] / l, a[2] / l)
def lerp(a, b, t): return a + (b - a) * t
def lerp3(a, b, t): return tuple(lerp(a[i], b[i], t) for i in range(3))
def smoothstep(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


class Maillage:
    """Sommets + faces (indices) + indice de matériau par face."""

    def __init__(self):
        self.v, self.f, self.m = [], [], []

    def ajouter(self, autre, materiau=None):
        base = len(self.v)
        self.v += autre.v
        for face, mat in zip(autre.f, autre.m):
            self.f.append([i + base for i in face])
            self.m.append(mat if materiau is None else materiau)
        return self

    def transformer(self, fn):
        self.v = [fn(p) for p in self.v]
        return self

    def miroir_x(self):
        self.v = [(-x, y, z) for x, y, z in self.v]
        self.f = [list(reversed(face)) for face in self.f]
        return self


def sphere_uv(segments=12, anneaux=8, deform=None, materiau=0):
    """Sphère unité (pôles sur ±Z, la tête) déformée par deform(ux, uy, uz) -> point."""
    m = Maillage()
    deform = deform or (lambda x, y, z: (x, y, z))
    m.v.append(deform(0.0, 0.0, -1.0))
    for i in range(1, anneaux):
        phi = math.pi * i / anneaux
        for j in range(segments):
            th = 2 * math.pi * j / segments
            m.v.append(deform(math.sin(phi) * math.cos(th), math.sin(phi) * math.sin(th), -math.cos(phi)))
    m.v.append(deform(0.0, 0.0, 1.0))
    haut = len(m.v) - 1
    for j in range(segments):
        m.f.append([0, 1 + (j + 1) % segments, 1 + j])
    for i in range(anneaux - 2):
        a, b = 1 + i * segments, 1 + (i + 1) * segments
        for j in range(segments):
            k = (j + 1) % segments
            m.f.append([a + j, a + k, b + k, b + j])
    der = 1 + (anneaux - 2) * segments
    for j in range(segments):
        m.f.append([der + j, der + (j + 1) % segments, haut])
    m.m = [materiau] * len(m.f)
    return m


def ellipsoide(centre, rayons, segments=12, anneaux=8, bosses=0.0, graine=0, materiau=0):
    def d(x, y, z):
        k = 1.0
        if bosses:
            k += bosses * math.sin(5 * x + graine) * math.sin(4 * z + 2 * graine) * math.cos(3 * y)
        return (centre[0] + x * rayons[0] * k, centre[1] + y * rayons[1] * k, centre[2] + z * rayons[2] * k)
    return sphere_uv(segments, anneaux, d, materiau)


def tube(points, rayons, cotes=8, aplatir=1.0, fermer=True, materiau=0):
    """Tube le long d'une polyligne (transport parallèle du repère). rayons : un par point."""
    m = Maillage()
    n = len(points)
    tangentes = []
    for i in range(n):
        a = points[max(i - 1, 0)]
        b = points[min(i + 1, n - 1)]
        tangentes.append(norm(sub(b, a)))
    ref = (0.0, 1.0, 0.0) if abs(tangentes[0][1]) < 0.9 else (1.0, 0.0, 0.0)
    normale = norm(cross(tangentes[0], ref))
    for i in range(n):
        t = tangentes[i]
        normale = norm(sub(normale, mul(t, dot(normale, t))))
        binorm = cross(t, normale)
        for k in range(cotes):
            a = 2 * math.pi * k / cotes
            off = add(mul(normale, math.cos(a) * rayons[i]), mul(binorm, math.sin(a) * rayons[i]))
            off = (off[0], off[1] * aplatir, off[2])
            m.v.append(add(points[i], off))
    for i in range(n - 1):
        for k in range(cotes):
            a, b = i * cotes + k, i * cotes + (k + 1) % cotes
            m.f.append([a, b, b + cotes, a + cotes])
    if fermer:
        debut, fin = len(m.v), len(m.v) + 1
        m.v.append(points[0])
        m.v.append(points[-1])
        der = (n - 1) * cotes
        for k in range(cotes):
            m.f.append([debut, (k + 1) % cotes, k])
            m.f.append([fin, der + k, der + (k + 1) % cotes])
    m.m = [materiau] * len(m.f)
    return m


def catmull(points, pas=4):
    """Lisse une polyligne de contrôle (Catmull-Rom)."""
    res = []
    p = [points[0]] + points + [points[-1]]
    for i in range(1, len(p) - 2):
        for s in range(pas):
            t = s / pas
            t2, t3 = t * t, t * t * t
            res.append(tuple(0.5 * (2 * p[i][c] + (-p[i - 1][c] + p[i + 1][c]) * t
                                    + (2 * p[i - 1][c] - 5 * p[i][c] + 4 * p[i + 1][c] - p[i + 2][c]) * t2
                                    + (-p[i - 1][c] + 3 * p[i][c] - 3 * p[i + 1][c] + p[i + 2][c]) * t3) for c in range(3)))
    res.append(points[-1])
    return res


def plaque(contour, epaisseur, materiau=0):
    """Plaque fine (palmure) : polygone convexe en éventail, extrudé vers le bas."""
    m = Maillage()
    n = len(contour)
    m.v += contour
    m.v += [(x, y - epaisseur, z) for x, y, z in contour]
    m.f.append(list(range(n)))
    m.f.append(list(reversed(range(n, 2 * n))))
    for i in range(n):
        j = (i + 1) % n
        m.f.append([i, n + i, n + j, j])
    m.m = [materiau] * len(m.f)
    return m


# ---------------------------------------------------------------------------------------------
# Silhouette du corps (repère de l'objet Grenouille, centre du corps à l'origine)
# ---------------------------------------------------------------------------------------------

DEMI_LARGEUR, DEMI_HAUTEUR, DEMI_LONGUEUR = 0.085, 0.025, 0.15


def largeur(uz):
    """Facteur de largeur le long du corps : hanches arrondies, ventre large, léger cou,
    tête large et plate, museau arrondi."""
    cou = 0.07 * math.exp(-((uz - 0.42) / 0.1) ** 2)
    taille = 0.06 * math.exp(-((uz + 0.55) / 0.12) ** 2)  # creux de la taille, devant les hanches (itérations 36 et 42)
    hanches = 0.045 * math.exp(-((uz + 0.76) / 0.1) ** 2)  # hanches marquées là où les cuisses s'attachent (itération 42)
    return 0.92 - 0.08 * uz - 0.22 * uz * uz - cou - taille + hanches


def hauteur(uz):
    """Ventre bombé, tête plus plate."""
    return 1.0 - 0.25 * uz * uz - 0.15 * max(0.0, uz) ** 3


def point_corps(ux, uy, uz):
    y = uy * DEMI_HAUTEUR * hauteur(uz)
    if uy < 0:
        y *= 0.55  # dos aplati contre le plateau
    return (ux * DEMI_LARGEUR * largeur(uz), y, uz * DEMI_LONGUEUR)


def dessus_corps(x, z):
    """Hauteur de la surface ventrale (le dessus) au point (x, z)."""
    uz = z / DEMI_LONGUEUR
    w = DEMI_LARGEUR * largeur(uz)
    r = min(1.0, abs(x) / w)
    return DEMI_HAUTEUR * hauteur(uz) * math.sqrt(max(0.0, 1 - r * r))


SEGMENTS_CORPS, ANNEAUX_CORPS = 28, 16
DEBUT_BOUCHE = 0.62  # la bouche fait le tour du museau à partir de uz = 0.62


def yeux_et_bouche(m, pupille, tympan=0):
    """Yeux globuleux (matériau 2 : iris doré) sous leurs paupières et tympans, sur les côtés de la tête,
    avec une pupille noire horizontale (matériau « pupille ») tournée vers l'extérieur.
    Grenouille sur le dos : les yeux dépassent sur les côtés."""
    for s in (1, -1):
        uz = 0.7
        x = s * DEMI_LARGEUR * largeur(uz) * 0.74
        oeil = (x, -0.002, uz * DEMI_LONGUEUR)
        m.ajouter(ellipsoide(oeil, (0.0085, 0.0085, 0.0095), 12, 8), materiau=2)
        m.ajouter(ellipsoide(add(oeil, (s * 0.0072, 0.0004, 0.0)), (0.0018, 0.0026, 0.0048), 8, 5), materiau=pupille)
        # paupière (couleur de peau) qui recouvre le dessus (côté dos) de l'œil
        m.ajouter(ellipsoide(add(oeil, (s * -0.0015, -0.0028, -0.0008)), (0.009, 0.0062, 0.0102), 10, 6), materiau=0)
        # tympan : disque sombre bien visible derrière l'œil (matériau « tympan »), cerclé d'un bourrelet de peau
        tymp = (s * DEMI_LARGEUR * largeur(0.5) * 0.93, -0.002, 0.5 * DEMI_LONGUEUR)
        m.ajouter(ellipsoide(tymp, (0.003, 0.0078, 0.0078), 10, 5), materiau=0)
        m.ajouter(ellipsoide(add(tymp, (s * 0.0006, 0.0, 0.0)), (0.0029, 0.0062, 0.0062), 10, 5), materiau=tympan)
        # narine : petite fente sombre en haut du museau (côté dos), à demi enfoncée dans la peau
        u = norm((s * 0.2, -0.34, 0.92))
        q = point_corps(*u)
        m.ajouter(ellipsoide((q[0] * 0.97, q[1] * 0.92, q[2]), (0.0014, 0.0011, 0.0019), 6, 4), materiau=pupille)
    return m


def marquer_ventre_et_bouche(m, materiau_ventre, materiau_bouche, materiau_gorge=None, materiau_flanc=None):
    """Ventre et gorge pâles : bande longitudinale qui suit les méridiens (bord net, sans escalier).
    Bouche : une rangée de faces sombres le long du bord du museau (matériau des pupilles)."""
    seg = SEGMENTS_CORPS
    for idx in range(len(m.f)):
        face = m.f[idx]
        if len(face) != 4:
            continue
        anneau = (face[0] - 1) // seg
        j = (face[0] - 1) % seg
        th = 2 * math.pi * (j + 0.5) / seg
        uz = -math.cos(math.pi * (anneau + 1.5) / ANNEAUX_CORPS)
        if materiau_ventre is not None and math.sin(th) > 0.6 and m.m[idx] == 0:
            # Gorge (sous la tête) un peu plus jaune que le ventre, avec un léger dégradé
            m.m[idx] = materiau_gorge if materiau_gorge is not None and uz > 0.45 else materiau_ventre
        elif materiau_flanc is not None and 0.3 < math.sin(th) <= 0.6 and m.m[idx] == 0:
            m.m[idx] = materiau_flanc  # bande vert pâle : dégradé du vert du dos au crème du ventre
        if uz > DEBUT_BOUCHE and j in (0, seg // 2 - 1):
            m.m[idx] = materiau_bouche  # bouche sombre (même matériau que les pupilles)
        elif materiau_ventre is not None and uz > DEBUT_BOUCHE and j in (seg - 1, seg // 2) and m.m[idx] == 0:
            m.m[idx] = materiau_ventre  # lèvre supérieure pâle : liseré clair au-dessus de la bouche (itération 38)
    return m


TACHES_CORPS = [  # (ux, uy, uz, taille) : taches sombres sur les flancs (le dos est contre la planche)
    (0.97, -0.25, 0.35, 1.0), (0.98, 0.05, 0.12, 0.8), (0.96, -0.35, -0.1, 1.2), (0.99, 0.0, -0.32, 0.9),
    (0.95, -0.4, -0.55, 1.1), (0.98, -0.05, -0.82, 0.6), (0.97, 0.1, -0.7, 0.8),
]


def taches_corps(m, materiau):
    """Taches sombres arrondies (léopard) posées sur la peau verte des flancs, des deux côtés."""
    for ux, uy, uz, k in TACHES_CORPS:
        u0 = norm((ux, uy, uz))  # sur la sphère unité du corps
        e2 = norm(sub((0.0, 0.0, 1.0), mul(u0, u0[2])))  # tangente vers la tête
        e1 = cross(e2, u0)  # tangente verticale
        for s in (1, -1):
            c = (s * u0[0], u0[1], u0[2])
            t1 = (s * e1[0], e1[1], e1[2])
            t2 = (s * e2[0], e2[1], e2[2])

            def d(x, y, z, c=c, t1=t1, t2=t2, k=k):
                # La tache épouse la courbure du flanc : chaque sommet est reprojeté sur la peau,
                # puis poussé de moins d'un millimètre vers l'extérieur.
                q = point_corps(*norm(add(c, add(mul(t1, y * 0.2 * k), mul(t2, z * 0.06 * k)))))
                t = 1.0 + 0.004 + x * 0.006
                return (q[0] * t, q[1] * t, q[2])
            m.ajouter(sphere_uv(6, 3, d), materiau=materiau)
    return m


def plis_dorso_lateraux(m, materiau):
    """Plis dorso-latéraux : deux bourrelets de peau pâle, de l'arrière du tympan jusqu'aux hanches,
    à la limite du dos et des flancs (côté planche : la grenouille est sur le dos)."""
    for s in (1, -1):
        pts = []
        for i in range(9):
            uz = 0.42 - i * 0.125
            u = norm((s * 0.82, -0.55, uz))
            q = point_corps(*u)
            pts.append((q[0] * 1.004, q[1] * 1.004, q[2]))
        rayons = [0.0008, 0.0014, 0.0016, 0.0016, 0.0016, 0.0016, 0.0015, 0.0012, 0.0007]
        m.ajouter(tube(pts, rayons, cotes=5), materiau=materiau)
    return m


def taches_membre(m, chemin, rayons, positions, materiau, aplatir=0.75, finesse=(7, 4)):
    """Taches sombres sur les deux côtés d'un membre (un peu vers le dos), aux fractions « positions ».
    Chaque tache est une pièce courbe qui épouse le tube du membre (itération 37) : elle ne dépasse pas en bouton."""
    n = len(chemin) - 1
    for t in positions:
        i = min(n - 1, int(t * n))
        c, d = chemin[i], norm(sub(chemin[i + 1], chemin[i]))
        h = norm(cross(d, (0.0, 1.0, 0.0)))
        v = cross(h, d)
        if v[1] < 0:
            v = mul(v, -1.0)
        r = rayons[i]
        pente_av = (rayons[i + 1] - r) / max(1e-6, math.dist(chemin[i + 1], c))
        pente_ar = (r - rayons[i - 1]) / max(1e-6, math.dist(c, chemin[i - 1])) if i > 0 else pente_av
        for a0 in (-0.35, math.pi + 0.35):  # côtés du membre, légèrement tournés vers le dos (vers -Y)

            def f(x, y, z, c=c, d=d, h=h, v=v, r=r, a0=a0, pav=pente_av, par=pente_ar):
                a = a0 + y * 0.55
                rz = r + z * 0.0045 * (pav if z > 0 else par)  # le rayon du membre varie le long de la tache
                k = rz * (1.015 + x * 0.025)
                o = add(mul(h, math.cos(a) * k), mul(v, math.sin(a) * k))
                p = add(c, add(o, mul(d, z * 0.0045)))
                return (p[0], c[1] + (p[1] - c[1]) * aplatir, p[2])
            m.ajouter(sphere_uv(*finesse, f), materiau=materiau)
    return m


def cloaque_externe(m, materiau):
    """Orifice du cloaque, petite fente sombre au bout du corps, entre les cuisses."""
    m.ajouter(ellipsoide((0.0, 0.0025, -DEMI_LONGUEUR + 0.0015), (0.0032, 0.0022, 0.0022), 8, 5), materiau=materiau)
    return m


def corps():
    """Modèle fermé : corps lisse, ventre et gorge pâles (matériau 1), yeux (2), pupilles, bouche et cloaque (3)."""
    m = sphere_uv(SEGMENTS_CORPS, ANNEAUX_CORPS, point_corps)
    marquer_ventre_et_bouche(m, 1, 3, 4, 6)
    cloaque_externe(m, 3)
    taches_corps(m, 5)
    plis_dorso_lateraux(m, 1)
    return yeux_et_bouche(m, pupille=3, tympan=5)


FOND_CAVITE = -0.007   # fond de la cavité (le dos est à -0,014 : paroi dorsale d'environ 7 mm)
ENFONCEMENT = 0.019    # les organes sont enfoncés de 1,9 cm dans la cavité creuse (itération 21)


# Loges : creux du fond de la cavité qui épousent les organes posés dessus (centre x, z ; demi-tailles ; profondeur).
# Pas sous la colonne, les reins ni les corps gras, qui restent posés sur le fond.
LOGES = [
    ((0.044, 0.09), (0.016, 0.022), 0.0026),    # poumon gauche
    ((-0.044, 0.09), (0.016, 0.022), 0.0026),   # poumon droit
    ((0.028, 0.042), (0.02, 0.024), 0.002),     # lobes gauches du foie
    ((-0.028, 0.04), (0.02, 0.026), 0.002),     # lobe droit du foie
    ((0.042, 0.0), (0.014, 0.022), 0.0018),     # estomac
]


def loges(x, z):
    return sum(p * math.exp(-((x - cx) / sx) ** 2 - ((z - cz) / sz) ** 2) for (cx, cz), (sx, sz), p in LOGES)


def cavite():
    """Modèle ouvert : même silhouette, ventre creusé en vraie cavité (matériau 1 = intérieur) :
    parois presque verticales et fond bas, pour que les organes soient DANS le corps et pas posés dessus."""
    def d(ux, uy, uz):
        x, y, z = point_corps(ux, uy, uz)
        if uy > 0:
            r = math.sqrt(ux * ux + (uz * 1.05) ** 2)
            poids = smoothstep(0.95, 0.8, r) * smoothstep(0.82, 0.7, uz)
            y = lerp(y, FOND_CAVITE + 0.004 * r * r - loges(x, z), poids)
        return (x, y, z)

    m = sphere_uv(SEGMENTS_CORPS, ANNEAUX_CORPS, d)
    plein = sphere_uv(SEGMENTS_CORPS, ANNEAUX_CORPS, point_corps)  # même maillage, ventre non creusé
    for idx, face in enumerate(m.f):
        # Intérieur : faces dont un sommet au moins a été creusé (plus bas que le ventre plein).
        creux = [plein.v[i][1] - m.v[i][1] for i in face]
        if any(c > 0.002 for c in creux):
            m.m[idx] = 1
            # Paroi coupée (matériau 8) : le bord de la cavité, entre la peau et le fond, montre le muscle.
            if any(c < 0.002 for c in creux) or max(m.v[i][1] for i in face) > FOND_CAVITE + 0.0065:
                m.m[idx] = 8
    marquer_ventre_et_bouche(m, 11, 10, 12, 14)  # peau du ventre restée autour de la cavité : pâle comme le corps fermé
    yeux_et_bouche(m, pupille=10, tympan=13)
    cloaque_externe(m, 10)
    taches_corps(m, 13)
    plis_dorso_lateraux(m, 11)
    return fond_de_cavite(m)


def fond_de_cavite(m):
    """Organes non détachables posés au fond de la cavité, visibles une fois l'intestin retiré :
    corps gras jaune-orangé en doigts (réserves pour l'hiver, matériau 3) sur les côtés de l'arrière,
    et les deux reins rouge sombre allongés le long de la colonne (matériau 4)."""
    for s in (1, -1):
        base = (s * 0.03, FOND_CAVITE + 0.002, -0.03)
        for k in range(4):  # 4 doigts qui s'écartent vers l'arrière
            a = math.radians(-25 + 17 * k)
            bout = add(base, (s * 0.03 * math.sin(a), 0.001, -0.05 * math.cos(a)))
            milieu = add(mul(add(base, bout), 0.5), (0, 0.0015, 0))
            m.ajouter(tube(catmull([base, milieu, bout], 3), [0.004, 0.0048, 0.0045, 0.0038, 0.003, 0.0026, 0.002], cotes=6, aplatir=0.7), materiau=3)
        m.ajouter(ellipsoide((s * 0.011, FOND_CAVITE + 0.0015, -0.075), (0.0055, 0.0035, 0.02), 10, 6, bosses=0.03, graine=s), materiau=4)
    # Rate (matériau 5) : petite boule rouge sombre dans le mésentère, sous l'intestin, côté gauche.
    m.ajouter(ellipsoide((0.006, FOND_CAVITE + 0.0035, -0.05), (0.0042, 0.0034, 0.0046), 10, 6), materiau=5)
    # Colonne vertébrale (matériau 9) vue par le ventre : 9 vertèbres sur la ligne médiane, puis l'urostyle
    # (long os effilé vers le cloaque), entre les deux reins.
    for k in range(9):
        z = 0.075 - k * 0.0135
        m.ajouter(ellipsoide((0.0, FOND_CAVITE + 0.001, z), (0.0042, 0.0018, 0.0052), 6, 4), materiau=9)
        m.ajouter(ellipsoide((0.0, FOND_CAVITE + 0.0005, z), (0.009, 0.001, 0.0018), 4, 3), materiau=9)  # apophyses
    uro = [(0.0, FOND_CAVITE + 0.0012, -0.047), (0.0, FOND_CAVITE + 0.0012, -0.075), (0.0, FOND_CAVITE + 0.001, -0.1)]
    m.ajouter(tube(uro, [0.0028, 0.0022, 0.0012], cotes=6, aplatir=0.6), materiau=9)
    # Larynx et pharynx (matériau 6) : là où les deux bronches et l'œsophage se rejoignent, à l'avant.
    m.ajouter(ellipsoide((0.0, -0.002, 0.112), (0.006, 0.0042, 0.005), 10, 6), materiau=6)
    m.ajouter(ellipsoide((0.0, -0.001, 0.105), (0.0045, 0.0032, 0.0045), 8, 5), materiau=6)
    # Cloaque (même muqueuse, matériau 6) au bout du rectum, et vessie à deux lobes juste devant (matériau 7).
    m.ajouter(ellipsoide((0.0, -0.002, -0.132), (0.0055, 0.0038, 0.005), 10, 6), materiau=6)
    for s in (1, -1):
        m.ajouter(ellipsoide((s * 0.0085, FOND_CAVITE + 0.0035, -0.115), (0.0065, 0.0035, 0.0085), 10, 6), materiau=7)
    return m


# Rabats : pivot de chaque rabat (repère Grenouille) et décalage de l'objet Peau (voir Flap())
PIVOT_Y = 0.048
CHARNIERE_X, CHARNIERE_Y = 0.08, 0.006   # charnière des rabats dans la scène (DissectionSceneBuilder.FlapHingeX/Y)
ANGLE_OUVERTURE = 168.0                 # DissectionSceneBuilder.FlapOpenAngle
Z_RABAT = (-0.142, 0.128)   # itération 52 : jusqu'au bout de la cavité


FENTE_INCISION = 0.0012   # demi-largeur de la fente laissée par l'incision entre les deux rabats fermés


def epaisseur_rabat(t, ep):
    """Itération 54 : la peau s'amincit vers le bord de l'incision (t = 0, ligne médiane) : 1,2 mm au bord coupé,
    l'épaisseur pleine (ep) côté flanc, pour que la tranche se lise comme de la peau et pas comme une planche."""
    return lerp(0.0012, ep, min(1.0, t / 0.5))


def rabat_x_positif():
    """Peau du rabat en X+ (côté gauche de l'animal), épousant le ventre, dans le repère de son objet 'Peau'."""
    origine = (0.085 - 0.0425, PIVOT_Y, 0.0)
    nu, nv, ep = 6, 14, 0.003
    m = Maillage()
    dessus, dessous = [], []
    for j in range(nv + 1):
        z = lerp(Z_RABAT[0], Z_RABAT[1], j / nv)
        uz = z / DEMI_LONGUEUR
        w = DEMI_LARGEUR * largeur(uz)
        # Itération 52 : contour du rabat calé sur l'ouverture de la cavité (ellipse r < 0,95), un peu plus large
        # pour la recouvrir : bouts arrondis au lieu d'une dalle rectangulaire.
        frac = min(0.995, math.sqrt(max(0.0, 1.0 - (1.05 * uz) ** 2)) * 0.97 + 0.08)
        if uz < 0:
            # Itération 58 : bout arrière élargi (vu de la caméra, la tranche rouge de la cavité dépassait du rabat).
            frac = min(0.995, frac + 0.14 * min(1.0, -uz / 0.95) ** 4)
        for i in range(nu + 1):
            # Itération 56 : les bords de l'incision s'écartent un peu (fente de 2,4 mm sur la ligne médiane)
            x = FENTE_INCISION + (i / nu) * (w * frac - FENTE_INCISION)
            y = dessus_corps(x, z) + 0.0015
            dessus.append(sub((x, y, z), origine))
            dessous.append(sub((x, y - epaisseur_rabat(i / nu, ep), z), origine))
    m.v = dessus + dessous
    off = len(dessus)
    l = nu + 1
    for j in range(nv):
        for i in range(nu):
            a = j * l + i
            m.f.append([a, a + l, a + l + 1, a + 1])
            m.f.append([off + a, off + a + 1, off + a + l + 1, off + a + l])
    bords = [(j * l, (j + 1) * l) for j in range(nv)] + [(j * l + nu, (j + 1) * l + nu) for j in range(nv)]
    for k, (a, b) in enumerate(bords):
        m.f.append([a, off + a, off + b, b] if k >= nv else [a, b, off + b, off + a])
    for i in range(nu):
        a, b = i, i + 1
        m.f.append([a, b, off + b, off + a])
        a, b = nv * l + i, nv * l + i + 1
        m.f.append([a, off + a, off + b, b])
    # Dessus (matériau 0) : peau pâle du ventre ; dessous et tranche (matériau 1) : face interne, musculaire,
    # visible une fois le rabat rabattu sur la planche.
    # Itération 55 : la tranche (bords) est de la couleur de la peau, pas du muscle : rabats fermés, on ne voit plus
    # de liseré rouge autour d'eux ; seule la face interne (dessous) est musculaire.
    m.m = [1 if k < 2 * nv * nu and k % 2 == 1 else 0 for k in range(len(m.f))]
    vaisseaux_cutanes(m, origine, ep)
    return m


HAUTEUR_PLI = 0.002   # itération 61 : léger bombé du pli entre le flanc et le rabat couché
PAS_PLI = 3
LEVRE_PLI = 0.006   # itération 62
RACINE_BRAS_Z = 0.058   # itération 65 : z de la racine du bras (RACINE_PATTE_AVANT + DECALAGE_PATTE_AVANT)
RANG_VEINE_PLI = 9   # itération 64 : rangée du rabat où la veine musculo-cutanée passe dans le pli


def pli_rabat_x_positif():
    """Itération 61 : pli de peau qui relie le flanc au rabat ouvert (zones laissées vides entre le bord de la
    cavité et la charnière, de l'aisselle à la cuisse). Ruban épais comme le rabat, tendu du bord extérieur du
    rabat fermé (là où il rejoint la peau du ventre) jusqu'au bord du rabat couché, un peu bombé.
    Dessus : face interne de la peau (muscle, matériau 1) comme le rabat couché ; dessous : peau (matériau 0).
    Repère de l'objet : la charnière (CHARNIERE_X, CHARNIERE_Y, 0). Visible seulement rabat ouvert."""
    r = rabat_x_positif()
    nu, nv = 6, 14
    l = nu + 1
    off = (nv + 1) * l
    decal = (0.0425 - CHARNIERE_X, PIVOT_Y - CHARNIERE_Y)
    ang = math.radians(-ANGLE_OUVERTURE)

    def ferme(v):
        return (v[0] + decal[0], v[1] + decal[1], v[2])

    def ouvert(v):
        x, y, z = ferme(v)
        return (x * math.cos(ang) - y * math.sin(ang), x * math.sin(ang) + y * math.cos(ang), z)

    # Itération 63 : bord de l'ouverture de la cavité (haut de la paroi coupée, matériau 8) et hauteur de sa peau,
    # pour poser la lèvre sur le vrai bord et garder le ruban au-dessus de la peau du flanc.
    cav = cavite()
    paroi = {i for f, mm in zip(cav.f, cav.m) if mm == 8 for i in f}
    rangees = {}
    for i in paroi:
        v = cav.v[i]
        if v[0] >= 0:
            rangees.setdefault(round(v[2], 3), []).append(v)
    bord = sorted((z, max(q[0] for q in pts), max(q[1] for q in pts)) for z, pts in rangees.items())
    peau_cav = [cav.v[i] for i in {i for f, mm in zip(cav.f, cav.m) if mm in (0, 11, 12, 13, 14) for i in f}
                if cav.v[i][0] > 0.02]

    def bord_cavite(z):
        if z <= bord[0][0]:
            return bord[0][1:]
        for (z0, x0, y0), (z1, x1, y1) in zip(bord, bord[1:]):
            if z <= z1:
                t = (z - z0) / (z1 - z0)
                return lerp(x0, x1, t), lerp(y0, y1, t)
        return bord[-1][1:]

    def peau_sous(x, z):
        proches = [q[1] for q in peau_cav if abs(q[0] - x) < 0.004 and abs(q[2] - z) < 0.006]
        return max(proches) if proches else -1.0

    m = Maillage()
    couches = []
    # Dessus du ruban : du dessus du rabat fermé au dessus du rabat couché (son ancienne face interne) ;
    # dessous : du dessous du rabat fermé à la peau du rabat couché, tournée vers la planche.
    # Itération 62 : une lèvre de LEVRE_PLI vers la ligne médiane, posée sur le ventre, recouvre la bande de peau
    # verte qui restait entre le bord de la cavité et le départ du pli.
    # Itération 67 : lèvre fine (0,9 mm) qui s'épaissit jusqu'aux 3 mm du rabat : plus de marche sur le ventre.
    for depart, arrivee, ecart, fin in ((0, off, 0.0015, 0.0006), (off, 0, -0.0015, -0.0003)):
        couche = []
        for j in range(nv + 1):
            a = ferme(r.v[depart + j * l + nu])
            xb, yb = bord_cavite(a[2])
            # Calée sur le bord de la cavité côté cuisses seulement : à l'avant, elle recouvrirait les poumons.
            x = a[0] + CHARNIERE_X - LEVRE_PLI
            # Itération 65 : idem à l'aisselle, pour recouvrir la racine du bras laissée à nu par la découpe.
            aisselle = math.exp(-((a[2] - RACINE_BRAS_Z) / 0.02) ** 2)
            x = lerp(x, min(x, xb - 0.004), max(smoothstep(0.02, -0.02, a[2]), aisselle))
            y = max(yb, peau_sous(x, a[2])) + fin
            couche.append((x - CHARNIERE_X, y - CHARNIERE_Y, a[2]))
        levre = list(couche)
        couche = []   # itération 64 : le ruban part directement de la lèvre (une rangée de moins pour le budget)
        for k in range(PAS_PLI + 1):
            t = k / PAS_PLI
            for j in range(nv + 1):
                # Itération 64 : le ruban part de la lèvre et plus du bord du rabat fermé, qui est bas sur le flanc :
                # plus de creux (ni de sillon sombre) le long du pli.
                a = levre[j]
                b = ouvert(r.v[arrivee + j * l + nu])
                p = lerp3(a, b, t)
                y = p[1] + HAUTEUR_PLI * math.sin(math.pi * t)
                # Itération 63 : le ruban ne passe jamais sous la peau du flanc (le bombé des hanches perçait
                # le pli d'un liseré pâle) : au moins 1,5 mm au-dessus (dessus du ruban), 1,5 mm en dessous (dessous).
                if k < PAS_PLI:   # le bout côté rabat reste soudé au bord du rabat couché
                    y = max(y, peau_sous(p[0] + CHARNIERE_X, p[2]) + lerp(fin, ecart, t) - CHARNIERE_Y)
                couche.append((p[0], y, p[2]))
        couches.append(couche)
    rangs = PAS_PLI
    m.v = couches[0] + couches[1]
    o = len(couches[0])
    n = nv + 1
    for k in range(rangs):
        for j in range(nv):
            a = k * n + j
            m.f.append([a, a + 1, a + n + 1, a + n]); m.m.append(1)
            m.f.append([o + a, o + a + n, o + a + n + 1, o + a + 1]); m.m.append(0)
    # Bouts (avant / arrière) et les deux bords (côté ventre, côté rabat) : peau
    for k in range(rangs):
        a, b = k * n, (k + 1) * n
        m.f.append([a, a + n, o + a + n, o + a]); m.m.append(0)
        a, b = k * n + nv, (k + 1) * n + nv
        m.f.append([a, o + a, o + b, b]); m.m.append(0)
    # Tranche de la lèvre (face interne). Côté rabat, pas de tranche : elle serait cachée par celle du rabat couché.
    for j in range(nv):
        m.f.append([j, o + j, o + j + 1, j + 1]); m.m.append(1)
    # Itération 64 : la veine musculo-cutanée traverse le pli (matériau 2), du rabat couché à la paroi du corps.
    veine = [add(couches[0][k * n + RANG_VEINE_PLI], (0, 0.0006, 0)) for k in range(rangs + 1)]
    m.ajouter(tube(list(reversed(veine)), [0.0008] * (rangs - 1) + [0.0006, 0.0004], cotes=4), materiau=2)
    return m


def vaisseaux_cutanes(m, origine, ep):
    """Itération 53 : face interne de la peau parcourue de vaisseaux (matériau 2), visibles une fois le rabat
    retourné sur la planche : une veine cutanée le long du flanc et ses branches vers la ligne médiane."""
    def sous(x, z):  # point juste sous la face interne du rabat fermé (repère de l'objet Peau)
        t = x / max(1e-6, w(z) * 0.97)
        return sub((x, dessus_corps(x, z) + 0.0015 - epaisseur_rabat(t, ep) - 0.0005, z), origine)

    def w(z):
        return DEMI_LARGEUR * largeur(z / DEMI_LONGUEUR)
    # veine principale : le long du flanc, aux deux tiers de la largeur
    zs = [lerp(-0.105, 0.095, k / 10) for k in range(11)]
    tronc = [sous(0.62 * w(z), z) for z in zs]
    m.ajouter(tube(tronc, [0.0009] * len(tronc), cotes=4), materiau=2)
    # branches obliques vers la ligne médiane, de plus en plus fines
    for k in (2, 4, 6, 8):
        z0 = zs[k]
        pts = [sous(f * w(z0) * 0.62, z0 + (1 - f) * 0.012 * (1 if k % 4 else -1)) for f in (1.0, 0.75, 0.5, 0.3)]
        m.ajouter(tube(pts, [0.0007, 0.0006, 0.0005, 0.0003], cotes=4), materiau=2)
    # Itération 64 : veine musculo-cutanée, de la veine du flanc jusqu'au bord extérieur du rabat, où elle passe
    # dans le pli puis dans la paroi du corps (pli_rabat_x_positif la prolonge).
    # Posée sur les sommets du dessous (les cordes) et pas sur la courbe du ventre, sinon elle s'enfonce dans le
    # rabat entre deux sommets, près du bord.
    zv = lerp(Z_RABAT[0], Z_RABAT[1], RANG_VEINE_PLI / 14)
    dessous = [m.v[7 * 15 + RANG_VEINE_PLI * 7 + i] for i in (4, 5, 6)]
    dessous[-1] = sub(dessous[-1], (0.0008, 0, 0))
    pts = [sous(0.62 * w(zv), zv)] + [sub(p, (0, 0.0006, 0)) for p in dessous]
    m.ajouter(tube(pts, [0.0008] * 4, cotes=4), materiau=2)
    return m


# ---------------------------------------------------------------------------------------------
# Pattes (dans le repère de chaque objet Patte_*, côté X+ = gauche de l'animal ; l'autre en miroir)
# ---------------------------------------------------------------------------------------------

def doigts(base, directions, longueur, rayon, palmure):
    """Doigts fins avec pelote au bout ; palmure festonnée entre chaque paire de doigts."""
    m = Maillage()
    bouts = []
    for d, l in directions:
        d = norm(d)
        lg = longueur * l
        pts = [base, add(base, mul(d, lg * 0.5)), add(add(base, mul(d, lg)), (0, -0.001, 0))]
        m.ajouter(tube(pts, [rayon, rayon * 0.8, rayon * 0.6], cotes=5))
        m.ajouter(ellipsoide(pts[-1], (rayon * 1.25, rayon * 0.8, rayon * 1.25), 6, 4))
        # tubercule sous-articulaire pâle (matériau 1) sous la jointure du doigt, côté paume (vers le haut)
        m.ajouter(ellipsoide(add(pts[1], (0.0, rayon * 0.7, 0.0)), (rayon * 0.6, rayon * 0.45, rayon * 0.6), 5, 3), materiau=1)
        bouts.append((d, lg))
    if palmure:
        h = (0, 0.0008, 0)
        for (d1, l1), (d2, l2) in zip(bouts, bouts[1:]):
            a = add(add(base, mul(d1, l1 * 0.82)), h)
            b = add(add(base, mul(d2, l2 * 0.82)), h)
            milieu = norm(add(d1, d2))
            c = add(add(base, mul(milieu, min(l1, l2) * 0.4)), h)  # creux du feston entre les doigts
            o = add(base, h)
            # Bord festonné en arc (courbe de Bézier a -> c -> b), en éventail depuis la base des doigts.
            bord = []
            for k in range(7):
                t = k / 6
                bord.append(add(add(mul(a, (1 - t) ** 2), mul(c, 2 * t * (1 - t))), mul(b, t * t)))
            for p, q in zip(bord, bord[1:]):
                m.ajouter(plaque([o, p, q], 0.001))
    return m


def profondeur_corps(p):
    """Position d'un point (repère Grenouille) par rapport à la peau du corps : < 1 dedans, 1 sur la peau, > 1 dehors."""
    uz = p[2] / DEMI_LONGUEUR
    uy = p[1] / (DEMI_HAUTEUR * hauteur(uz) * (0.55 if p[1] < 0 else 1.0))
    ux = p[0] / (DEMI_LARGEUR * largeur(uz))
    return math.sqrt(ux * ux + uy * uy + uz * uz)


EVASEMENT_RACINE = 0.35   # la racine d'un membre s'évase de 35 % là où elle entre dans le corps (itération 41)


def membre(ctrl, profil, cotes=8, aplatir=0.75, pas=5, decalage=None):
    """Membre lisse : profil(t) donne le rayon le long du membre (t de 0 à 1).
    La face tournée vers le haut (le dessous de la patte, grenouille sur le dos) est pâle (matériau 1).
    decalage : position de l'objet patte dans le repère Grenouille ; la racine s'évase alors en congé
    là où elle traverse la peau du corps, au lieu d'y entrer comme un tuyau coupé net."""
    chemin = catmull(ctrl, pas)
    n = len(chemin) - 1
    rayons = [profil(i / n) for i in range(n + 1)]
    if decalage is not None:
        for i, c in enumerate(chemin):
            s = profondeur_corps(add(c, decalage))
            if s < 1.25:
                rayons[i] *= 1.0 + EVASEMENT_RACINE * math.exp(-((s - 1.0) / 0.12) ** 2)
        # Bout arrondi en dôme (au lieu d'un disque plat) : ce qui dépasse de la peau reste rond.
        r0, lg = rayons[0], 0.0
        for i in range(len(chemin)):
            if i:
                lg += math.sqrt(dot(sub(chemin[i], chemin[i - 1]), sub(chemin[i], chemin[i - 1])))
            if lg >= r0:
                break
            rayons[i] *= max(0.2, math.sqrt(1.0 - (1.0 - lg / r0) ** 2))
    m = tube(chemin, rayons, cotes=cotes, aplatir=aplatir)
    m.rayons = rayons
    for idx in range(n * cotes):
        i = idx // cotes
        face = m.f[idx]
        c = mul(tuple(sum(m.v[j][k] for j in face) for k in range(3)), 1.0 / len(face))
        milieu = mul(add(chemin[i], chemin[i + 1]), 0.5)
        d = sub(c, milieu)
        if d[1] > 0.45 * math.sqrt(dot(d, d)):
            m.m[idx] = 1
    if decalage is not None:
        m.ajouter(conge(chemin, rayons, decalage, cotes, aplatir, tube_m=m))
    return m, chemin


def sur_la_peau(p):
    """Ramène un point (repère Grenouille) sur la peau du corps, en ne bougeant que x et y."""
    uz = max(-0.999, min(0.999, p[2] / DEMI_LONGUEUR))
    ux = p[0] / (DEMI_LARGEUR * largeur(uz))
    uy = p[1] / (DEMI_HAUTEUR * hauteur(uz) * (0.55 if p[1] < 0 else 1.0))
    f = math.sqrt(max(0.0, 1.0 - uz * uz) / max(1e-9, ux * ux + uy * uy))
    return (p[0] * f, p[1] * f, p[2])


def au_dessus_de_la_cavite(p, marge=0.03):
    """Vrai si un point de la peau (repère Grenouille) est sur le ventre ouvert du modèle ouvert
    (même zone que celle creusée par cavite(), élargie de « marge » pour garder le bord net)."""
    if p[1] <= 0:
        return False
    uz = max(-0.999, min(0.999, p[2] / DEMI_LONGUEUR))
    ux = p[0] / (DEMI_LARGEUR * largeur(uz))
    r = math.sqrt(ux * ux + (uz * 1.05) ** 2)
    return smoothstep(0.95 + marge, 0.8 + marge, r) * smoothstep(0.82 + marge, 0.7 + marge, uz) > 0.02


LARGEUR_CONGE = 0.006   # le congé s'étale sur 6 mm du corps et 6 mm du membre (itération 43)


def conge(chemin, rayons, decalage, cotes, aplatir, rangees=4, tube_m=None):
    """Congé de raccord entre la racine d'un membre et la peau du corps : une collerette de peau qui part
    du corps à plat et se relève pour épouser le membre, au lieu d'une simple intersection de deux volumes.
    Calculé dans le repère de la patte ; decalage la place dans le repère Grenouille."""
    m = Maillage()

    def repere(i):
        j = min(i, len(chemin) - 2)
        d = norm(sub(chemin[j + 1], chemin[j]))
        h = norm(cross(d, (0.0, 1.0, 0.0)))
        return h, cross(d, h)  # même sens de rotation que tube() : faces tournées vers l'extérieur

    def surfaces(phase):
        """surface du membre, angle par angle, pour chaque point du chemin"""
        out = []
        for k in range(cotes):
            a = phase + 2 * math.pi * k / cotes
            surf = []
            for i, c in enumerate(chemin):
                h, v = repere(i)
                o = add(mul(h, math.cos(a) * rayons[i]), mul(v, math.sin(a) * rayons[i]))
                surf.append(add(c, (o[0], o[1] * aplatir, o[2])))
            out.append(surf)
        return out

    def sorties_de(surfs):
        res = []
        for surf in surfs:
            i0 = next((i for i in range(1, len(surf)) if profondeur_corps(add(surf[i], decalage)) >= 1.0), None)
            if i0 is None:
                return None
            res.append(i0)
        return res

    sorties = sorties_de(surfaces(0.0))
    if sorties is None:
        return m
    # Itération 46 : côté membre, le congé s'arrête sur UN anneau du membre, juste après la dernière sortie,
    # au lieu d'un point différent par angle (qui froissait le congé là où le membre longe le corps).
    i_anneau = min(len(chemin) - 2, max(sorties) + 2)
    # Itération 49 : on cale les angles sur les sommets de cet anneau du tube, pour souder le congé au membre
    # (mêmes sommets, donc mêmes normales : plus de couture visible).
    phase = 0.0
    if tube_m is not None:
        h, v = repere(i_anneau)
        w = sub(tube_m.v[i_anneau * cotes], chemin[i_anneau])
        w = (w[0], w[1] / aplatir, w[2])
        phase = math.atan2(dot(w, v), dot(w, h))
    surfs = surfaces(phase)
    sorties = sorties_de(surfs)
    if sorties is None:
        return m
    sorties = [min(i0, i_anneau - 1) for i0 in sorties]
    rang = []
    for k, surf in enumerate(surfs):
        i0 = sorties[k]
        sa, sb = profondeur_corps(add(surf[i0 - 1], decalage)), profondeur_corps(add(surf[i0], decalage))
        t = (1.0 - sa) / max(1e-9, sb - sa)
        x0 = add(surf[i0 - 1], mul(sub(surf[i0], surf[i0 - 1]), t))     # sur la ligne de jonction
        p_membre = tube_m.v[i_anneau * cotes + k] if tube_m is not None else surf[i_anneau]
        t_membre = norm(sub(chemin[i_anneau + 1], chemin[i_anneau - 1]))
        # côté corps : on s'écarte du membre sur la peau
        axe = chemin[max(0, i0 - 1)]
        radial = sub(x0, axe)
        # on glisse sur la peau : direction radiale du membre projetée dans le plan tangent du corps
        xg, e = add(x0, decalage), 1e-4
        n_corps = norm(tuple(profondeur_corps(add(xg, tuple(e if q == k2 else 0.0 for q in range(3))))
                             - profondeur_corps(sub(xg, tuple(e if q == k2 else 0.0 for q in range(3)))) for k2 in range(3)))
        glisse = sub(radial, mul(n_corps, dot(radial, n_corps)))
        if dot(glisse, glisse) < 1e-12:
            glisse = radial
        # Itération 47 : le bord du congé ne s'étale pas au-dessus du trou de la cavité (modèle ouvert).
        largeur_ici = LARGEUR_CONGE
        while True:
            p_corps = sub(sur_la_peau(add(add(x0, mul(norm(glisse), largeur_ici)), decalage)), decalage)
            if not au_dessus_de_la_cavite(add(p_corps, decalage)) or largeur_ici < 0.0015:
                break
            largeur_ici *= 0.7
        t_corps = norm(sub(x0, p_corps))
        # courbe de Hermite du corps vers le membre
        lgc = math.dist(p_corps, p_membre) * 0.6  # tangentes modérées : pas de dépassement en languette
        ligne = []
        for r in range(rangees + 1):
            u = r / rangees
            h00, h10, h01, h11 = 2 * u ** 3 - 3 * u ** 2 + 1, u ** 3 - 2 * u ** 2 + u, -2 * u ** 3 + 3 * u ** 2, u ** 3 - u ** 2
            q = add(add(mul(p_corps, h00), mul(t_corps, h10 * lgc)), add(mul(p_membre, h01), mul(t_membre, h11 * lgc)))
            ligne.append(q)
        rang.append(ligne)
    # Sommets : rangées 0 à rangees-1 propres au congé ; la dernière rangée EST l'anneau du tube (soudure).
    base = len(tube_m.v) if tube_m is not None else 0
    n = rangees if tube_m is not None else rangees + 1
    for k in range(cotes):
        for r in range(n):
            m.v.append(rang[k][r])

    def sommet(k, r):
        if tube_m is not None and r == rangees:
            return i_anneau * cotes + k - base  # indice relatif : ramené dans le tube par ajouter()
        return k * n + r
    for k in range(cotes):
        k2 = (k + 1) % cotes
        for r in range(rangees):
            m.f.append([sommet(k, r), sommet(k2, r), sommet(k2, r + 1), sommet(k, r + 1)])
            # Couleur : côté corps, celle du corps (ventre pâle) ; côté membre, celle du membre (dessus pâle).
            c = mul(add(add(rang[k][r], rang[k2][r]), add(rang[k][r + 1], rang[k2][r + 1])), 0.25)
            if r < rangees // 2:
                q = add(c, decalage)
                uz = max(-0.999, min(0.999, q[2] / DEMI_LONGUEUR))
                ux = q[0] / (DEMI_LARGEUR * largeur(uz))
                uy = q[1] / (DEMI_HAUTEUR * hauteur(uz))
                pale = uy > 0.6 * math.sqrt(ux * ux + uy * uy)
            else:
                axe_proche = min(chemin, key=lambda q: math.dist(q, c))  # axe du membre au droit de la facette
                dd = sub(c, axe_proche)
                pale = dd[1] > 0.45 * math.sqrt(dot(dd, dd))
            m.m.append(1 if pale else 0)
    return m


DECALAGE_PATTE_ARRIERE = (0.12, 0.005, -0.13)   # position de l'objet patte gauche dans le repère Grenouille
DECALAGE_PATTE_AVANT = (0.1, 0.005, 0.12)
RACINE_PATTE_ARRIERE = (-0.085, 0.0034, 0.0217)   # premier point du membre, caché dans le corps mais hors de la cavité
RACINE_PATTE_AVANT = (-0.048, 0.0036, -0.062)   # itération 45 : épaule reculée derrière le tympan


def patte_arriere():
    """Patte arrière épinglée : cuisse musclée vers l'extérieur, jambe repliée vers l'arrière,
    long pied (tarse) et 5 orteils palmés. Nettement plus longue que la patte avant."""
    def profil(t):
        genou = 0.0025 * math.exp(-((t - 0.45) / 0.03) ** 2)   # genou marqué
        talon = 0.0012 * math.exp(-((t - 0.8) / 0.025) ** 2)   # talon
        if t < 0.45:   # cuisse : gros renflement musculaire, plus fine vers le genou
            return 0.0145 + 0.0055 * math.sin(math.pi * min(1.0, t / 0.4)) - 0.007 * t + genou
        if t < 0.8:    # jambe : mollet puis fine cheville
            u = (t - 0.45) / 0.35
            return 0.0092 + 0.0028 * math.sin(math.pi * u) - 0.0045 * u + genou + talon
        return lerp(0.005, 0.0038, (t - 0.8) / 0.2) + talon  # tarse
    ctrl = [RACINE_PATTE_ARRIERE,  # racine enfoncée sous la peau (itération 41 : plus de jour à la hanche)
            (-0.078, 0.004, 0.022), (-0.03, 0.01, 0.024), (0.05, 0.013, 0.012),   # hanche -> genou (relevé et écarté : itération 57)
            (0.034, 0.008, -0.03), (-0.004, 0.006, -0.06),                        # jambe -> cheville (écartée : itération 57)
            (0.004, 0.004, -0.09)]                                                 # tarse
    m, chemin = membre(ctrl, profil, cotes=12, pas=6, decalage=DECALAGE_PATTE_ARRIERE)
    taches_membre(m, chemin, m.rayons, (0.22, 0.34, 0.6, 0.72), 2, finesse=(6, 3))  # bandes sombres de la cuisse et de la jambe
    pied = chemin[-1]
    dirs = [((0.75, 0, -1), 0.6), ((0.4, 0, -1), 0.85), ((0.1, 0, -1), 1.0), ((-0.2, 0, -1), 0.8), ((-0.5, 0, -0.9), 0.55)]
    m.ajouter(doigts(pied, dirs, 0.05, 0.0024, palmure=True))
    return m


def patte_avant():
    """Patte avant : bras court, coude, avant-bras vers l'avant, 4 doigts non palmés."""
    def profil(t):
        if t < 0.5:
            return 0.0095 + 0.0015 * math.sin(math.pi * t / 0.5) - 0.003 * t
        return lerp(0.0075, 0.0045, (t - 0.5) / 0.5)
    ctrl = [RACINE_PATTE_AVANT,  # racine enfoncée sous la peau (itération 41)
            (-0.04, 0.004, -0.058), (-0.028, 0.007, -0.034), (0.008, 0.008, -0.01),  # épaule (derrière le tympan) -> coude
            (0.016, 0.007, 0.012), (0.02, 0.005, 0.03)]                               # avant-bras -> poignet
    m, chemin = membre(ctrl, profil, cotes=10, pas=6, decalage=DECALAGE_PATTE_AVANT)
    taches_membre(m, chemin, m.rayons, (0.3, 0.7), 2)
    main = chemin[-1]
    dirs = [((0.9, 0, 0.5), 0.6), ((0.4, 0, 1), 0.95), ((-0.05, 0, 1), 1.0), ((-0.5, 0, 0.8), 0.7)]
    m.ajouter(doigts(main, dirs, 0.026, 0.0021, palmure=False))
    return m


# ---------------------------------------------------------------------------------------------
# Organes (chacun centré sur l'origine de son objet Unity)
# ---------------------------------------------------------------------------------------------

# Disposition anatomique (repère Grenouille). La grenouille est sur le dos, tête vers +Z :
# la GAUCHE de l'animal est donc en X POSITIF (à droite du joueur), sa droite en X négatif.
# Sources : fiches de dissection (Biology Corner / LibreTexts, Carolina) et relecture SVT du projet.
#  - Cœur : sur la ligne médiane, en avant, niché entre les lobes du foie.
#  - Foie : le plus gros organe, 3 lobes (droit, gauche antérieur, gauche postérieur), brun-rouge.
#  - Poumons : 2 sacs spongieux, en avant et sur les côtés, plus profonds (sous le foie et le cœur).
#  - Estomac : à GAUCHE de l'animal, en J, sort de sous le lobe gauche du foie.
#  - Intestin : duodénum droit, iléon enroulé (tenu par le mésentère), gros intestin plus large
#    qui descend vers le cloaque, sur la ligne médiane à l'arrière.
POSITIONS = {   # Y : organes enfoncés dans la cavité creuse (itération 21)
    "Coeur": (0.0, 0.021, 0.078),
    "Foie": (0.0, 0.011, 0.045),
    "Poumon": (0.044, 0.006, 0.09),      # signe de X selon le côté (+ gauche, - droite)
    "Estomac": (0.034, 0.009, -0.012),
    "Intestin": (-0.006, 0.006, -0.072),
}


def coeur():
    """Cœur à 3 cavités, chacune de sa couleur pour les reconnaître :
    ventricule unique (sous-maillage 0, rouge vif) en cône pointant vers l'arrière, avec un léger sillon ;
    2 oreillettes en avant, plissées (sous-maillage 1, rouge sombre : sang qui revient au cœur) ;
    bulbe artériel (conus arteriosus) qui part du ventricule et se divise en deux troncs (sous-maillage 2, rose clair)."""
    m = Maillage()

    def ventricule(ux, uy, uz):
        k = 1.0 + 0.7 * uz if uz < 0 else 1.0 - 0.15 * uz   # cône arrondi, pointe vers l'arrière
        sillon = 1.0 - 0.06 * math.exp(-(ux / 0.18) ** 2) * max(0.0, uy)  # sillon médian sur la face visible
        return (ux * 0.0125 * k, uy * 0.0095 * k * sillon, -0.006 + uz * 0.015)
    m.ajouter(sphere_uv(14, 9, ventricule))

    def oreillette(s):
        c = (s * 0.0078, 0.0005, 0.0095)
        def d(ux, uy, uz):
            pli = 1.0 + 0.07 * math.sin(9 * ux + 5 * uz + s)   # paroi fine et plissée
            return (c[0] + ux * 0.0082 * pli, c[1] + uy * 0.0066 * pli, c[2] + uz * 0.0068 * pli)
        return sphere_uv(12, 7, d)
    m.ajouter(oreillette(1), materiau=1)    # oreillette gauche (sang oxygéné des poumons)
    m.ajouter(oreillette(-1), materiau=1)   # oreillette droite (sang du corps)

    bulbe = catmull([(-0.002, 0.007, 0.0), (-0.003, 0.0095, 0.007), (0.0, 0.009, 0.014)], 3)
    m.ajouter(tube(bulbe, [0.0038 - 0.0002 * i for i in range(len(bulbe))], cotes=8), materiau=2)
    for s in (1, -1):  # troncs artériels gauche et droit
        m.ajouter(tube(catmull([(0.0, 0.009, 0.014), (0.006 * s, 0.008, 0.019), (0.011 * s, 0.006, 0.021)], 2),
                       [0.0025, 0.0023, 0.0021, 0.002, 0.0019], cotes=6), materiau=2)
    return m


def poumon_gauche():
    """Sac spongieux, plus large à l'arrière, s'affinant vers la bronche (vers la tête et le centre).
    Surface en petites alvéoles (bosses régulières) pour qu'on reconnaisse un tissu spongieux."""
    def d(ux, uy, uz):
        k = 1.0 + 0.07 * math.sin(7 * ux + 1) * math.sin(6 * uz) + 0.05 * math.cos(8 * uy + 3 * uz)
        alveoles = 1.0 + 0.045 * abs(math.sin(15 * ux) * math.sin(13 * uz + 0.7) * math.cos(11 * uy))
        pointe = 1.0 - 0.35 * max(0.0, uz)
        k *= alveoles
        return (ux * 0.017 * k * pointe, uy * 0.0095 * k * pointe, uz * 0.025 * k)
    m = sphere_uv(22, 14, d)
    m.ajouter(tube([(-0.002, 0.0, 0.022), (-0.007, 0.001, 0.029)], [0.0025, 0.002], cotes=6))
    return m


def lobe(centre, rayons, pointe=0.35, graine=0, segments=14, anneaux=8):
    """Lobe de foie en feuille : bombé au centre, bords fins, effilé vers l'arrière (-Z)."""
    def d(ux, uy, uz):
        effile = 1.0 - pointe * max(0.0, -uz)
        bord = 1.0 - 0.45 * (ux * ux)                       # plus fin vers les bords
        k = 1.0 + 0.035 * math.sin(5 * ux + graine) * math.sin(4 * uz + 2 * graine)
        return (centre[0] + ux * rayons[0] * effile * k, centre[1] + uy * rayons[1] * bord * k, centre[2] + uz * rayons[2] * k)
    return sphere_uv(segments, anneaux, d)


def foie():
    """3 lobes brun-rouge en feuille (sous-maillage 0) et vésicule biliaire verte (sous-maillage 1),
    nichée entre le lobe droit et les lobes gauches. Le lobe droit (X-) et les lobes gauches (X+) encadrent le cœur."""
    m = Maillage()
    m.ajouter(lobe((-0.027, 0.0, 0.006), (0.024, 0.0078, 0.031), pointe=0.4, graine=1))   # droit
    m.ajouter(lobe((0.027, 0.0, 0.012), (0.024, 0.0078, 0.027), pointe=0.3, graine=2))    # gauche antérieur
    m.ajouter(lobe((0.032, -0.003, -0.022), (0.018, 0.0068, 0.021), pointe=0.45, graine=3, segments=12, anneaux=7))  # gauche postérieur
    m.ajouter(ellipsoide((0.0, -0.002, 0.0), (0.016, 0.006, 0.014), 8, 5))                 # pont médian
    m.ajouter(ellipsoide((-0.011, 0.004, -0.013), (0.0055, 0.0038, 0.0075), 10, 6), materiau=1)  # vésicule biliaire
    return m


def estomac():
    """Estomac en J, à gauche de l'animal : part de l'œsophage (près du centre, sous le cœur),
    descend le long du flanc gauche puis revient vers le centre jusqu'au pylore.
    Paroi épaisse marquée de plis longitudinaux ; le pylore (sous-maillage 1) est un anneau serré
    qui ferme l'estomac côté duodénum."""
    ctrl = [(-0.022, 0.003, 0.05), (-0.01, 0.002, 0.035), (0.004, 0.0, 0.015), (0.006, 0.0, -0.008),
            (-0.002, 0.0, -0.026), (-0.016, 0.0, -0.032)]
    chemin = catmull(ctrl, 4)
    n = len(chemin)
    r = [0.0045 + 0.0085 * math.sin(math.pi * min(1.0, 0.15 + i / (n * 0.85))) for i in range(n)]
    r[-1] = 0.004
    cotes = 16
    m = tube(chemin, r, cotes=cotes, aplatir=0.75)
    # Plis : un côté sur deux légèrement rentré, sauf aux deux extrémités.
    for i in range(1, n - 1):
        for k in range(0, cotes, 2):
            idx = i * cotes + k
            c = chemin[i]
            m.v[idx] = add(c, mul(sub(m.v[idx], c), 0.9))
    # Pylore : anneau serré au bout de l'estomac
    fin, avant = chemin[-1], chemin[-2]
    axe = norm(sub(fin, avant))
    u = norm(cross(axe, (0.0, 1.0, 0.0)))
    v = cross(axe, u)
    centre = add(fin, mul(axe, -0.0015))
    cercle = [add(centre, add(mul(u, 0.0043 * math.cos(2 * math.pi * k / 14)), mul(v, 0.0043 * 0.75 * math.sin(2 * math.pi * k / 14)))) for k in range(15)]
    m.ajouter(tube(cercle, [0.0016] * 15, cotes=5, fermer=False), materiau=1)
    # Pancréas (sous-maillage 2) : bande pâle et aplatie le long du duodénum, juste après le pylore.
    pancreas = catmull([(-0.019, -0.003, -0.027), (-0.028, -0.0035, -0.026), (-0.038, -0.003, -0.028)], 3)
    m.ajouter(tube(pancreas, [0.0026, 0.003, 0.0032, 0.0031, 0.0029, 0.0026, 0.0022], cotes=7, aplatir=0.55), materiau=2)
    return m


def intestin():
    """Duodénum (droit) depuis le pylore, iléon enroulé, puis gros intestin plus large vers le cloaque.
    L'origine (0, 0, 0) est au centre de l'iléon ; le pylore est en (0.024, 0, 0.028)."""
    m = Maillage()
    duodenum = [(0.024, 0.002, 0.028), (0.012, 0.003, 0.03), (-0.006, 0.003, 0.028), (-0.024, 0.002, 0.024)]
    ileon = [(-0.034, 0.002, 0.018)]
    rangs = [0.016, 0.004, -0.008]
    for k, z in enumerate(rangs):
        xs = (-0.028, 0.026) if k % 2 == 0 else (0.026, -0.028)
        ileon += [(xs[0], 0.003 * (k % 2), z), (0.0, 0.005, z + 0.0015 * (-1) ** k), (xs[1], 0.003 * ((k + 1) % 2), z)]
    ileon.append((-0.03, 0.002, -0.018))
    chemin = catmull(duodenum[:-1] + [duodenum[-1]] + ileon, 3)
    m.ajouter(tube(chemin, [0.0055 + 0.0006 * math.sin(i * 1.7) for i in range(len(chemin))], cotes=8, aplatir=0.8))
    gros = catmull([(-0.03, 0.002, -0.018), (-0.014, 0.002, -0.026), (-0.002, 0.001, -0.036), (0.0, 0.0, -0.05)], 3)
    m.ajouter(tube(gros, [lerp(0.006, 0.0095, min(1, i / 4)) for i in range(len(gros))], cotes=9, aplatir=0.8))
    # Mésentère (sous-maillage 1) : fine membrane qui tient les anses de l'iléon, sous les anses,
    # parcourue de petits vaisseaux (sous-maillage 2) qui partent de sa racine vers chaque anse.
    contour = [(-0.031, -0.0035, 0.02), (0.0, -0.0035, 0.024), (0.028, -0.0035, 0.018), (0.029, -0.0035, -0.01),
               (0.0, -0.0035, -0.014), (-0.031, -0.0035, -0.016)]
    m.ajouter(plaque(contour, 0.0008), materiau=1)
    racine = (0.0, -0.0025, 0.004)
    for bout in [(-0.026, -0.0025, 0.017), (0.024, -0.0025, 0.017), (-0.026, -0.0025, -0.01), (0.024, -0.0025, -0.008),
                 (-0.024, -0.0025, 0.004), (0.024, -0.0025, 0.004)]:
        milieu = add(mul(add(racine, bout), 0.5), (0.0, 0.0, 0.003 if bout[2] > 0.004 else -0.003))
        m.ajouter(tube(catmull([racine, milieu, bout], 3), [0.0009, 0.0008, 0.0007, 0.0006, 0.0005, 0.0005, 0.0004], cotes=4), materiau=2)
    return m


# ---------------------------------------------------------------------------------------------
# Liaisons (vaisseaux, bronches, œsophage, cholédoque, rectum) : relient chaque organe au corps.
# Dans le repère Grenouille (= Modele_Ouvert). Chaque liaison part du point d'attache de l'organe
# (POINTS_SECTION, là où on coupe) et rejoint le corps. La version « _Coupee » ne garde que le
# moignon côté corps, une fois l'organe détaché.
# ---------------------------------------------------------------------------------------------

# Point d'attache dans le repère de l'organe (identique à GrenouilleModeles.PointsSection, côté X+ pour le poumon)
POINTS_SECTION = {
    "Coeur": (0.0, 0.009, 0.018),
    "Poumon": (-0.007, 0.002, 0.029),
    "Foie": (0.0, 0.006, 0.0),
    "Estomac": (-0.022, 0.005, 0.05),
    "Intestin": (0.0, 0.003, -0.05),
}

# Couleur de rendu des liaisons (le vrai matériau est créé par GrenouilleModeles dans Unity)
COULEURS["Vaisseau"] = (0.7, 0.12, 0.18)
COULEURS["Conduit"] = (0.92, 0.75, 0.7)


def point_section(organe, cote=1):
    o = POSITIONS[organe]
    s = POINTS_SECTION[organe]
    return (cote * o[0] + cote * s[0], o[1] + s[1], o[2] + s[2])


def chemins_liaison(organe, cote=1):
    """Polylignes de contrôle (du point d'attache vers le corps) et rayon de chaque liaison.
    Les points après le point d'attache sont descendus avec les organes (cavité creuse), sans passer sous le fond."""
    return [([c[0]] + [(p[0], max(FOND_CAVITE + 0.0025, p[1] - ENFONCEMENT), p[2]) for p in c[1:]], r)
            for c, r in _chemins_bruts(organe, cote)]


def _chemins_bruts(organe, cote=1):
    a = point_section(organe, cote)
    if organe == "Coeur":   # deux crosses aortiques qui partent vers la tête puis plongent sur les côtés
        return [([a, (0.012 * s, 0.047, 0.104), (0.028 * s, 0.036, 0.114), (0.04 * s, 0.018, 0.112)], 0.0022)
                for s in (1, -1)]
    if organe == "Poumon":  # bronche vers le larynx, sur la ligne médiane
        return [([a, (cote * 0.024, 0.024, 0.11), (cote * 0.008, 0.02, 0.113), (0.0, 0.016, 0.114)], 0.0018)]
    if organe == "Foie":    # canal cholédoque et veine porte vers le duodénum
        return [([a, (0.004, 0.034, 0.028), (0.01, 0.029, 0.004), (0.013, 0.026, -0.036)], 0.0018)]
    if organe == "Estomac": # œsophage vers la bouche, sous le cœur
        return [([a, (0.008, 0.03, 0.06), (0.003, 0.024, 0.09), (0.0, 0.018, 0.105)], 0.0028)]
    if organe == "Intestin":  # rectum vers le cloaque
        return [([a, (-0.004, 0.022, -0.127), (0.0, 0.019, -0.131), (0.0, 0.016, -0.133)], 0.0034)]
    raise ValueError(organe)


def liaison(organe, cote=1, coupee=False):
    """Tube(s) lisse(s) le long des chemins. Coupée : ne garde que la moitié côté corps."""
    m = Maillage()
    for ctrl, r in chemins_liaison(organe, cote):
        chemin = catmull(ctrl, 4)
        if coupee:
            chemin = chemin[len(chemin) // 2:]
        n = len(chemin)
        rayons = [r * (1.0 - 0.15 * i / max(1, n - 1)) for i in range(n)]
        t = tube(chemin, rayons, cotes=6)
        if coupee:  # tranche du moignon (sous-maillage 1) : le bouchon côté coupe, plus sombre
            debut = n * 6
            for idx, face in enumerate(t.f):
                if face[0] == debut:
                    t.m[idx] = 1
        m.ajouter(t)
        if organe == "Poumon":  # bronche : anneaux de cartilage réguliers
            for i in range(1, n - 1, 2):
                m.ajouter(anneau(chemin[i], norm(sub(chemin[i + 1], chemin[i - 1])), rayons[i] * 1.3, 0.0005))
    return m


def anneau(centre, axe, rayon, epaisseur, n=8):
    """Petit tore autour de « axe » (anneau de cartilage, sphincter...)."""
    ref = (0.0, 1.0, 0.0) if abs(axe[1]) < 0.9 else (1.0, 0.0, 0.0)
    u = norm(cross(axe, ref))
    v = cross(axe, u)
    cercle = [add(centre, add(mul(u, rayon * math.cos(2 * math.pi * k / n)), mul(v, rayon * math.sin(2 * math.pi * k / n)))) for k in range(n + 1)]
    return tube(cercle, [epaisseur] * (n + 1), cotes=3, fermer=False)


def bout_de_liaison(organe, cote=1):
    """Bout de liaison qui reste sur l'organe une fois coupé (repère de l'organe) : début du chemin de chaque liaison."""
    m = Maillage()
    o = POSITIONS[organe]
    centre = (cote * o[0], o[1], o[2])
    for ctrl, r in chemins_liaison(organe, cote):
        chemin = [sub(p, centre) for p in catmull(ctrl, 4)[:4]]
        m.ajouter(tube(chemin, [r * 0.95] * len(chemin), cotes=6))
    return m


def organe_detache(maillage, nb_materiaux, organe, cote=1):
    """L'organe et son bout de liaison (dernier sous-maillage) : le modèle montré une fois l'organe coupé."""
    m = Maillage().ajouter(maillage)
    return m.ajouter(bout_de_liaison(organe, cote), materiau=nb_materiaux)


def repere_coupe(organe, cote=1):
    """Bague rouge autour de la liaison, au point d'attache : « coupe ici ». Centrée sur le point d'attache
    (l'objet Point_Section_* de Unity), perpendiculaire à la liaison."""
    chemins = chemins_liaison(organe, cote)
    a = chemins[0][0][0]
    axe = norm(tuple(sum(c) for c in zip(*[sub(catmull(ctrl, 4)[1], a) for ctrl, _ in chemins])))
    r = max(r for _, r in chemins) * (1.9 if len(chemins) == 1 else 2.6)
    ref = (0.0, 1.0, 0.0) if abs(axe[1]) < 0.9 else (1.0, 0.0, 0.0)
    u = norm(cross(axe, ref))
    v = cross(axe, u)
    n = 16
    cercle = [add(mul(u, r * math.cos(2 * math.pi * k / n)), mul(v, r * math.sin(2 * math.pi * k / n))) for k in range(n + 1)]
    return tube(cercle, [0.0009] * (n + 1), cotes=5, fermer=False)


# ---------------------------------------------------------------------------------------------
# Blender : création des objets, export FBX, rendus de contrôle
# ---------------------------------------------------------------------------------------------

def vers_blender(p):
    """Repère Unity -> Blender pour l'export FBX (avant -Z, haut Y, transformation appliquée).
    Unity inverse X à l'import : (x, y, z) Unity == (-x, -z, y) Blender."""
    return (-p[0], -p[2], p[1])


def materiau(nom):
    mat = bpy.data.materials.get(nom)
    if mat is None:
        mat = bpy.data.materials.new(nom)
        c = COULEURS.get(nom, (0.7, 0.7, 0.7))
        mat.diffuse_color = (*c, 1.0)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = (*c, 1.0)
            bsdf.inputs["Roughness"].default_value = 0.55
    return mat


def creer_objet(nom, maillage, materiaux):
    # Faces triées par matériau : l'import FBX de Unity numérote les sous-maillages dans l'ordre où les matériaux
    # apparaissent ; triées, le sous-maillage N de Unity est bien le matériau N du script.
    ordre = sorted(range(len(maillage.f)), key=lambda i: maillage.m[i])
    trie = Maillage()
    trie.v = maillage.v
    trie.f = [maillage.f[i] for i in ordre]
    trie.m = [maillage.m[i] for i in ordre]
    maillage = trie
    me = bpy.data.meshes.new(nom)
    me.from_pydata([vers_blender(p) for p in maillage.v], [], maillage.f)
    for i, poly in enumerate(me.polygons):
        poly.material_index = maillage.m[i]
    me.validate()
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    for poly in me.polygons:
        poly.use_smooth = True
    ob = bpy.data.objects.new(nom, me)
    for nom_mat in materiaux:
        ob.data.materials.append(materiau(nom_mat))
    bpy.context.scene.collection.objects.link(ob)
    return ob


def triangles(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)


def exporter(ob):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    chemin = os.path.join(SORTIE, ob.name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=chemin, use_selection=True, object_types={"MESH"},
        apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type="FACE",
        add_leaf_bones=False, bake_anim=False, path_mode="STRIP", embed_textures=False)
    return chemin


def construire():
    """Retourne {nom: (maillage, matériaux, position de l'objet dans le repère Grenouille)}.
    Suffixe _G / _D = côté GAUCHE / DROIT DE L'ANIMAL (sur le dos : gauche en X+, droite en X-)."""
    px, py, pz = POSITIONS["Poumon"]
    pieces = {
        "Corps": (corps(), ["Peau", "Ventre", "Oeil", "Pupille", "Gorge", "Tache", "Flanc"], (0, 0, 0)),
        "Cavite": (cavite(), ["Peau", "Cavite", "Oeil", "CorpsGras", "Rein", "Rate", "Larynx", "Vessie", "Muscle", "Os", "Pupille", "Ventre", "Gorge", "Tache", "Flanc"], (0, 0, 0)),
        "Rabat_G": (rabat_x_positif(), ["Ventre", "Muscle", "Vaisseau"], (0.0425, PIVOT_Y, 0)),
        "Rabat_D": (rabat_x_positif().miroir_x(), ["Ventre", "Muscle", "Vaisseau"], (-0.0425, PIVOT_Y, 0)),
        "Pli_G": (pli_rabat_x_positif(), ["Ventre", "Muscle", "Vaisseau"], (CHARNIERE_X, CHARNIERE_Y, 0)),
        "Pli_D": (pli_rabat_x_positif().miroir_x(), ["Ventre", "Muscle", "Vaisseau"], (-CHARNIERE_X, CHARNIERE_Y, 0)),
        "Patte_Arriere_G": (patte_arriere(), ["Peau", "Ventre", "Tache"], DECALAGE_PATTE_ARRIERE),
        "Patte_Arriere_D": (patte_arriere().miroir_x(), ["Peau", "Ventre", "Tache"], (-0.12, 0.005, -0.13)),
        "Patte_Avant_G": (patte_avant(), ["Peau", "Ventre", "Tache"], DECALAGE_PATTE_AVANT),
        "Patte_Avant_D": (patte_avant().miroir_x(), ["Peau", "Ventre", "Tache"], (-0.1, 0.005, 0.12)),
        "Coeur": (coeur(), ["Coeur", "Oreillette", "Bulbe"], POSITIONS["Coeur"]),
        "Poumon_G": (poumon_gauche(), ["Poumon"], (px, py, pz)),
        "Poumon_D": (poumon_gauche().miroir_x(), ["Poumon"], (-px, py, pz)),
        "Foie": (foie(), ["Foie", "Vesicule"], POSITIONS["Foie"]),
        "Estomac": (estomac(), ["Estomac", "Pylore", "Pancreas"], POSITIONS["Estomac"]),
        "Intestin": (intestin(), ["Intestin", "Mesentere", "Vaisseau"], POSITIONS["Intestin"]),
    }
    for nom in ("Coeur", "Foie", "Estomac", "Intestin", "Poumon_G", "Poumon_D"):
        maillage, mats, pos = pieces[nom]
        organe, cote = (nom[:6], 1 if nom.endswith("G") else -1) if nom.startswith("Poumon") else (nom, 1)
        bout = "Vaisseau" if organe == "Coeur" else "Conduit"
        pieces[f"{nom}_Detache"] = (organe_detache(maillage, len(mats), organe, cote), mats + [bout], pos)
    for organe in ("Coeur", "Foie", "Estomac", "Intestin"):
        mat = "Vaisseau" if organe == "Coeur" else "Conduit"
        pieces[f"Liaison_{organe}"] = (liaison(organe), [mat], (0, 0, 0))
        pieces[f"Liaison_{organe}_Coupee"] = (liaison(organe, coupee=True), [mat, "Section"], (0, 0, 0))
        pieces[f"Repere_Coupe_{organe}"] = (repere_coupe(organe), ["Repere"], point_section(organe))
    for suffixe, cote in (("G", 1), ("D", -1)):
        pieces[f"Liaison_Poumon_{suffixe}"] = (liaison("Poumon", cote), ["Conduit"], (0, 0, 0))
        pieces[f"Liaison_Poumon_{suffixe}_Coupee"] = (liaison("Poumon", cote, coupee=True), ["Conduit", "Section"], (0, 0, 0))
        pieces[f"Repere_Coupe_Poumon_{suffixe}"] = (repere_coupe("Poumon", cote), ["Repere"], point_section("Poumon", cote))
    return pieces


def vider_scene():
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    for me in list(bpy.data.meshes):
        bpy.data.meshes.remove(me)


def rendus(dossier, objets, positions):
    """Rendus de contrôle : grenouille fermée, grenouille ouverte, organes."""
    os.makedirs(dossier, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 24
    sc.cycles.device = "CPU"
    sc.render.resolution_x, sc.render.resolution_y = 1000, 750
    sc.render.film_transparent = False
    monde = bpy.data.worlds.new("Monde")
    monde.use_nodes = True
    monde.node_tree.nodes["Background"].inputs[0].default_value = (0.82, 0.85, 0.9, 1)
    monde.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    sc.world = monde

    soleil = bpy.data.objects.new("Soleil", bpy.data.lights.new("Soleil", "SUN"))
    soleil.data.energy = 3.5
    soleil.rotation_euler = (math.radians(35), math.radians(-20), math.radians(30))
    sc.collection.objects.link(soleil)

    # Plateau
    bpy.ops.mesh.primitive_plane_add(size=1.2, location=(0, 0, -0.016))
    plateau = bpy.context.active_object
    plateau.data.materials.append(materiau("Inox"))
    plateau.active_material.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.75, 0.77, 0.8, 1)

    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    cam.data.lens = 50
    sc.collection.objects.link(cam)
    sc.camera = cam

    for nom, ob in objets.items():
        ob.location = vers_blender(positions[nom])

    def vue(fichier, visibles, oeil, cible):
        for nom, ob in objets.items():
            ob.hide_render = nom not in visibles
        cam.location = vers_blender(oeil)
        direction = sub(vers_blender(cible), vers_blender(oeil))
        cam.rotation_euler = _visee(direction)
        sc.render.filepath = os.path.join(dossier, fichier)
        bpy.ops.render.render(write_still=True)

    pattes = ["Patte_Arriere_G", "Patte_Arriere_D", "Patte_Avant_G", "Patte_Avant_D"]
    organes = ["Coeur", "Poumon_G", "Poumon_D", "Foie", "Estomac", "Intestin"]
    organes += [n for n in objets if (n.startswith("Liaison_") and not n.endswith("_Coupee")) or n.startswith("Repere_")]
    vue("1_fermee.png", ["Corps"] + pattes, (0.0, 0.42, -0.42), (0, 0, 0.0))
    vue("0_tete.png", ["Corps"] + pattes, (0.2, 0.12, 0.3), (0, 0, 0.07))
    # Gros plans de la liaison membre-corps (itérations 41 à 50)
    vue("6_hanche.png", ["Corps"] + pattes, (0.12, 0.1, -0.03), (0.045, 0.005, -0.105))
    vue("7_epaule.png", ["Corps"] + pattes, (0.12, 0.1, 0.14), (0.05, 0.005, 0.07))
    # Modèle ouvert, rabats encore fermés (juste après l'incision) : ils doivent recouvrir la cavité.
    vue("8_rabats_fermes.png", ["Cavite", "Rabat_G", "Rabat_D"] + pattes, (0.0, 0.42, -0.36), (0, 0, 0.0))
    # Rabats ouverts : rotation autour de leur pivot (comme FlapOpener)
    for nom, signe in (("Rabat_G", -1), ("Rabat_D", 1)):
        ob = objets[nom]
        # Même charnière et même angle que la scène Unity (DissectionSceneBuilder.FlapHinge*, FlapOpenAngle)
        pivot = (CHARNIERE_X if signe < 0 else -CHARNIERE_X, CHARNIERE_Y, 0)
        ang = math.radians(ANGLE_OUVERTURE * signe)
        lx, ly = positions[nom][0] - pivot[0], positions[nom][1] - pivot[1]
        # Rotation Unity autour de +Z == rotation Blender autour de +Y du même angle
        nx = lx * math.cos(ang) - ly * math.sin(ang)
        ny = lx * math.sin(ang) + ly * math.cos(ang)
        ob.location = vers_blender((pivot[0] + nx, pivot[1] + ny, 0))
        ob.rotation_euler = (0, ang, 0)
    vue("2_ouverte.png", ["Cavite", "Rabat_G", "Rabat_D", "Pli_G", "Pli_D"] + pattes + organes, (0.0, 0.42, -0.36), (0, 0, 0.0))
    # Itération 66 : vue rasante du flanc (comme dans le casque, joueur à côté de la planche) pour juger le pli
    vue("9_pli_rasant.png", ["Cavite", "Rabat_G", "Rabat_D", "Pli_G", "Pli_D"] + pattes + organes, (0.3, 0.16, -0.2), (0.06, 0.0, 0.0))
    vue("3_organes.png", ["Cavite"] + organes, (0.0, 0.3, -0.17), (0, 0.02, 0.0))
    vue("4_fond.png", ["Cavite", "Coeur", "Foie", "Poumon_G", "Poumon_D"], (0.0, 0.3, -0.25), (0, 0.0, -0.06))
    vue("5_profil.png", ["Cavite"] + organes, (0.26, 0.07, -0.02), (0, 0.008, 0.0))


def _visee(direction):
    from mathutils import Vector
    return Vector(direction).to_track_quat("-Z", "Y").to_euler()


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    dossier_rendus = args[args.index("--rendus") + 1] if "--rendus" in args else None

    vider_scene()
    os.makedirs(SORTIE, exist_ok=True)
    pieces = construire()
    objets, positions, total = {}, {}, 0
    for nom, (maillage, mats, pos) in pieces.items():
        ob = creer_objet(nom, maillage, mats)
        objets[nom] = ob
        positions[nom] = pos
        exporter(ob)
        n = triangles(ob)
        total += n
        print(f"{nom:16s} {n:5d} triangles")
    print(f"{'Total':16s} {total:5d} triangles -> {SORTIE}")

    if dossier_rendus:
        rendus(dossier_rendus, objets, positions)


if __name__ == "__main__":
    main()
