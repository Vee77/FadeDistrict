# Builds the practice head from MakeHuman / MPFB CC0 assets and exports it for Unity.
# Run:  blender -b -P ArtSource/make_head.py          (needs the MPFB add-on enabled; not --factory-startup)
# Output: Unity/Assets/FadeDistrict/Art/Head/{head.bytes, *.png}
import os, shutil, struct
import bpy
from mathutils import Vector
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(HERE, "mpfb_assets")
OUT = os.path.join(HERE, "..", "Unity", "Assets", "FadeDistrict", "Art", "Head")
os.makedirs(OUT, exist_ok=True)


def asset(*p):
    return os.path.join(ASSETS, *p)


def add(body, kind, folder, name):
    return HumanService.add_mhclo_asset(asset(folder, name, name + ".mhclo"), body, asset_type=kind,
                                        subdiv_levels=0, material_type="MAKESKIN")


def evaluated(obj, subdiv):
    if subdiv:
        m = obj.modifiers.new("smooth", "SUBSURF")
        m.levels = subdiv
    dg = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(dg)
    mesh = bpy.data.meshes.new_from_object(ev, depsgraph=dg)
    mesh.transform(obj.matrix_world)
    mesh.calc_loop_triangles()
    return mesh


def corner_data(mesh, keep):
    """Split vertices by (vertex, uv) and keep triangles whose vertices pass keep()."""
    uvs = mesh.uv_layers.active.data
    normals = mesh.vertex_normals
    index, verts, tris = {}, [], []
    for t in mesh.loop_triangles:
        cos = [mesh.vertices[v].co for v in t.vertices]
        if not all(keep(c) for c in cos):
            continue
        tri = []
        for v, loop in zip(t.vertices, t.loops):
            uv = uvs[loop].uv
            key = (v, round(uv.x, 5), round(uv.y, 5))
            if key not in index:
                index[key] = len(verts)
                verts.append((mesh.vertices[v].co.copy(), normals[v].vector.copy(), (uv.x, uv.y)))
            tri.append(index[key])
        tris.append(tri)
    return verts, tris


# The five customers: (file suffix, age, muscle, weight, (asian, caucasian, african), skin, eye colour)
CUSTOMERS = [
    ("", 0.47, 0.55, 0.47, (0.0, 1.0, 0.0), "young_caucasian_male/young_lightskinned_male_diffuse.png", "brown"),
    ("_dre", 0.45, 0.68, 0.45, (0.0, 0.0, 1.0), "young_african_male/young_darkskinned_male_diffuse.png", "brownlight"),
    ("_reyes", 0.64, 0.45, 0.68, (0.15, 0.7, 0.15), "middleage_caucasian_male/middleage_lightskinned_male_diffuse.png", "brown"),
    ("_kenji", 0.44, 0.45, 0.35, (1.0, 0.0, 0.0), "young_asian_male/young_lightskinned_male_diffuse3.png", "brown"),
    ("_walt", 0.90, 0.35, 0.55, (0.0, 1.0, 0.0), "old_caucasian_male/old_lightskinned_male_diffuse.png", "grey"),
]

for suffix, age, muscle, weight, race, skin_png, eye_colour in CUSTOMERS:
    bpy.ops.wm.read_homefile(use_empty=True)
    macro = TargetService.get_default_macro_info_dict()
    macro.update(gender=1.0, age=age, muscle=muscle, weight=weight)
    macro["race"] = dict(asian=race[0], caucasian=race[1], african=race[2])
    body = HumanService.create_human(macro_detail_dict=macro)
    eyes = add(body, "Eyes", "eyes", "high-poly")
    brows = add(body, "Eyebrows", "eyebrows", "eyebrow001")
    lashes = add(body, "Eyelashes", "eyelashes", "eyelashes01")
    eye_mesh = evaluated(eyes, 0)
    eye_c = sum((v.co for v in eye_mesh.vertices), Vector()) / len(eye_mesh.vertices)
    body_mesh = evaluated(body, 2)

    eye_z = eye_c.z
    # Bust crop: head, neck and the top of the shoulders.
    CUT_Z, CUT_X = eye_z - 0.29, 0.25
    keep = lambda c: c.z > CUT_Z and abs(c.x) < CUT_X

    parts = [("skin", corner_data(body_mesh, keep)),
             ("eyes", corner_data(eye_mesh, lambda c: True)),
             ("brows", corner_data(evaluated(brows, 1), lambda c: True)),
             ("lashes", corner_data(evaluated(lashes, 0), lambda c: True))]

    # Landmarks (Blender space: face looks toward -Y, Z is up)
    skin = parts[0][1][0]
    head = [p for p, _, _ in skin if p.z > eye_z - 0.02]
    top_z = max(p.z for p in head)
    min_y, max_y = min(p.y for p in head), max(p.y for p in head)
    band = [p for p, _, _ in skin if eye_z - 0.075 < p.z < eye_z + 0.04]
    ear_x = max(p.x for p in band)
    ear = [p for p in band if p.x > ear_x - 0.014]
    ear_y = sum(p.y for p in ear) / len(ear)
    ear_top, ear_bottom = max(p.z for p in ear), min(p.z for p in ear)
    centre = Vector((0.0, (min_y + max_y) * 0.5, eye_z + 0.012))
    print("[head] eye_z %.3f top %.3f y %.3f..%.3f ear y %.3f z %.3f..%.3f x %.3f" %
          (eye_z, top_z, min_y, max_y, ear_y, ear_bottom, ear_top, ear_x))


    def u(v):
        """Blender -> Unity axes (Z-up to Y-up)."""
        return (v.x, v.z, v.y)


    def origin(v):
        return Vector((v.x - centre.x, v.y - centre.y, v.z - centre.z))


    with open(os.path.join(OUT, "head%s.bytes" % suffix), "wb") as f:
        f.write(b"FDH1")
        # landmarks, relative to the head centre, in Unity axes
        e = origin(Vector((ear_x, ear_y, ear_top)))
        f.write(struct.pack("<6f", eye_z - centre.z, top_z - centre.z, ear_top - centre.z,
                            ear_bottom - centre.z, ear_y - centre.y, ear_x))
        f.write(struct.pack("<i", len(parts)))
        for name, (verts, tris) in parts:
            f.write(struct.pack("<i", len(name)) + name.encode())
            f.write(struct.pack("<i", len(verts)))
            for p, n, uv in verts:
                f.write(struct.pack("<8f", *u(origin(p)), *u(n), *uv))
            f.write(struct.pack("<i", len(tris)))
            for a, b, c in tris:          # axis swap mirrors the data, so flip the winding
                f.write(struct.pack("<3i", a, c, b))
            print("[head]", name, "verts", len(verts), "tris", len(tris))

    shutil.copyfile(os.path.join(ASSETS, "skins", skin_png), os.path.join(OUT, "skin%s.png" % suffix))
    shutil.copyfile(os.path.join(ASSETS, "eyes", "materials", eye_colour + "_eye.png"), os.path.join(OUT, "eye%s.png" % suffix))

for src, dst in (("eyebrows/eyebrow001/eyebrow001.png", "brow.png"),
                 ("eyelashes/eyelashes01/eyelashes01.png", "lash.png")):
    shutil.copyfile(os.path.join(ASSETS, src), os.path.join(OUT, dst))
print("[head] done")