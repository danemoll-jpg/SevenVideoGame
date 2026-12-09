"""QF64 (after Dan's OK): the approved Meshy models -> game-ready FBX for Unity.

F:/blender/blender.exe --background --factory-startup --python Tools/Blender/qf64_export.py -- <repo> [name ...]
Reads Art/Source/qf64/<name>/<name>_meshy.glb and Tools/Blender/qf64_export.json (per model: length m, nose yaw deg, target tris),
writes Art/Export/qf64/<name>/<name>.fbx + Textures/<name>_gray.png (base colour -> grey, lifted a little so blacks still read)
+ Textures/<name>_glow.png (the bright accent strips -> the white emission mask: "glow = white emission")
+ <name>_info.json (size, tris) and orthographic previews Docs/Previews/qf64/export/<name>_top|side|front.png with a 0.25 m grid and
axis labels (x right, y forward = Unity +z, z up) - the rider points in qf64_export.json are read off these.
Steps (like cleanup_prop.py): join -> weld -> decimate -> turn the nose to -Y (Unity +Z after the FBX axis conversion) -> scale so the
longest horizontal side is the length -> origin at the bottom centre -> textures -> FBX (Y up, -Z forward).
"""
import bpy, bmesh, os, sys, math, json
from mathutils import Vector, Matrix

argv = sys.argv[sys.argv.index("--") + 1:]
ROOT = argv[0]; ONLY = argv[1:]
CFG = json.load(open(os.path.join(ROOT, "Tools", "Blender", "qf64_export.json")))
PREV = os.path.join(ROOT, "Docs", "Previews", "qf64", "export"); os.makedirs(PREV, exist_ok=True)


def log(*a): print("[qf64_export]", *a, flush=True)


def textures(ob, name, texd):
    mat = ob.material_slots[0].material if ob.material_slots else None
    if mat is None or not mat.node_tree: log(name, "no material"); return
    bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    def img_of(sock):
        s = bsdf.inputs.get(sock) if bsdf else None
        if s is None or not s.is_linked: return None
        n = s.links[0].from_node
        while n is not None and n.type != "TEX_IMAGE":
            n = n.inputs[0].links[0].from_node if n.inputs and n.inputs[0].is_linked else None
        return n.image if n is not None else None
    base = img_of("Base Color"); emi = img_of("Emission")
    log(name, "base", base.name if base else None, base.size[:] if base else None, "emission", emi.name if emi else None)
    if base is None: return
    S = 2048
    b2 = base.copy(); b2.scale(S, S); px = list(b2.pixels)
    e = None
    if emi is not None:
        e2 = emi.copy(); e2.scale(S, S); e = list(e2.pixels)
    gray = [0.0] * len(px); glow = [0.0] * len(px); lit = 0
    for i in range(0, len(px), 4):
        r, g, b = px[i], px[i + 1], px[i + 2]
        l = 0.2126 * r + 0.7152 * g + 0.0722 * b
        mx = max(r, g, b); mn = min(r, g, b); sat = (mx - mn) / mx if mx > 1e-4 else 0.0
        # glow: Meshy's own emission map if it gave one, else the bright painted strips (bright, and either white or a saturated accent)
        if e is not None: gl = max(0.0, (0.2126 * e[i] + 0.7152 * e[i + 1] + 0.0722 * e[i + 2]) - 0.08) / 0.92
        else: gl = 1.0 if (l > 0.82 or (mx > 0.85 and sat > 0.5)) else 0.0
        gl = min(1.0, gl); lit += gl > 0.3
        gv = 0.07 + 0.88 * (l ** 0.9)
        gray[i] = gray[i + 1] = gray[i + 2] = gv; gray[i + 3] = 1.0
        glow[i] = glow[i + 1] = glow[i + 2] = gl; glow[i + 3] = 1.0
    for data, fn in ((gray, "_gray.png"), (glow, "_glow.png")):
        im = bpy.data.images.new(name + fn, S, S); im.pixels[:] = data; im.filepath_raw = os.path.join(texd, name + fn); im.file_format = "PNG"; im.save()
    log(name, f"glow pixels {lit * 100.0 / (len(px) / 4):.1f} %")


def ortho(ob, name, view):
    sc = bpy.context.scene
    for o in list(sc.collection.objects):
        if o.name.startswith("_prev"): bpy.data.objects.remove(o)
    ob.data.update(); bpy.context.view_layer.update()
    vs = [v.co for v in ob.data.vertices]
    mn = Vector((min(c.x for c in vs), min(c.y for c in vs), min(c.z for c in vs))); mx = Vector((max(c.x for c in vs), max(c.y for c in vs), max(c.z for c in vs))); c = (mn + mx) / 2; ext = max(mx - mn) * 0.62 + 0.2
    cam = bpy.data.cameras.new("_prevcam"); cam.type = "ORTHO"; cam.ortho_scale = ext * 2
    co = bpy.data.objects.new("_prevcam", cam); sc.collection.objects.link(co); sc.camera = co
    if view == "top": co.location = (c.x, c.y, mx.z + 10); co.rotation_euler = (0, 0, 0)
    elif view == "side": co.location = (mx.x + 10, c.y, c.z); co.rotation_euler = (math.radians(90), 0, math.radians(90))
    else: co.location = (c.x, mn.y - 10, c.z); co.rotation_euler = (math.radians(90), 0, 0)
    sc.render.filepath = os.path.join(PREV, f"{name}_{view}.png"); bpy.ops.render.render(write_still=True)
    # the mapping of pixels to metres for the overlay (written next to the image)
    return {"view": view, "center": [c.x, c.y, c.z], "ortho": cam.ortho_scale}


def main():
    for name, cfg in CFG.items():
        if name.startswith("_") or (ONLY and name not in ONLY): continue
        src = os.path.join(ROOT, "Art", "Source", "qf64", name, name + "_meshy.glb")
        out = os.path.join(ROOT, "Art", "Export", "qf64", name); texd = os.path.join(out, "Textures"); os.makedirs(texd, exist_ok=True)
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=src)
        ms = [o for o in bpy.data.objects if o.type == "MESH"]
        for o in bpy.data.objects: o.select_set(o.type == "MESH")
        bpy.context.view_layer.objects.active = ms[0]
        if len(ms) > 1: bpy.ops.object.join()
        ob = bpy.context.view_layer.objects.active
        bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM"); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        for o in list(bpy.data.objects):
            if o != ob: bpy.data.objects.remove(o)
        ob.name = name
        n0 = sum(len(p.vertices) - 2 for p in ob.data.polygons)
        bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); bm.to_mesh(ob.data); bm.free()
        tris = cfg.get("tris", 24000)
        if n0 > tris:
            mod = ob.modifiers.new("dec", "DECIMATE"); mod.ratio = tris / n0; bpy.ops.object.modifier_apply(modifier="dec")
        n1 = sum(len(p.vertices) - 2 for p in ob.data.polygons)
        R = Matrix.Rotation(math.radians(cfg.get("yaw", 0.0)), 3, "Z")
        co = [R @ v.co for v in ob.data.vertices]
        mn = Vector((min(c.x for c in co), min(c.y for c in co), min(c.z for c in co))); mx = Vector((max(c.x for c in co), max(c.y for c in co), max(c.z for c in co)))
        k = cfg["length"] / max(mx.x - mn.x, mx.y - mn.y); ctr = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
        for v, c in zip(ob.data.vertices, co): v.co = (c - ctr) * k
        ob.data.update()
        # normals after the edit (no zero normals: weld above + recalculated)
        bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(ob.data); bm.free()
        for p in ob.data.polygons: p.use_smooth = True
        ob.data.use_auto_smooth = True; ob.data.auto_smooth_angle = math.radians(40)
        dims = (mx - mn) * k
        textures(ob, name, texd)
        info = {"name": name, "tris_in": n0, "tris": n1, "size_xyz_blender": [dims.x, dims.y, dims.z], "yaw": cfg.get("yaw", 0.0), "scale": k}
        # previews: grey clay lit flat, so the shape reads for picking points
        sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x = 900; sc.render.resolution_y = 900
        w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.75, 0.75, 1)
        sun = bpy.data.lights.new("sun", "SUN"); sun.energy = 2.5; so = bpy.data.objects.new("sun", sun); sc.collection.objects.link(so); so.rotation_euler = (math.radians(35), math.radians(15), math.radians(-30))
        sc.view_settings.view_transform = "Standard"
        info["views"] = [ortho(ob, name, v) for v in ("top", "side", "front")]
        json.dump(info, open(os.path.join(out, name + "_info.json"), "w"), indent=1)
        # export: Unity's axes (Y up, Blender -Y = Unity +Z)
        for o in bpy.data.objects: o.select_set(o == ob)
        bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), use_selection=True, axis_forward="-Z", axis_up="Y",
                                 apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", path_mode="STRIP", bake_space_transform=True)
        log(f"{name}: {n0} -> {n1} tris, {dims.x:.2f} x {dims.y:.2f} x {dims.z:.2f} m (yaw {cfg.get('yaw', 0):.0f})")


main()
