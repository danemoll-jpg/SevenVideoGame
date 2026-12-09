"""QF64: turntable previews of Dan's Meshy models, greyscale, each beside its rider (true scale), for Dan's approval.

F:/blender/blender.exe --background --factory-startup --python Tools/Blender/qf64_turntables.py -- <repo> [name ...]
-> Docs/Previews/qf64/<name>/<name>_tt_00..07.png (8 angles, 45 deg apart) + <name>_sizes.txt
(the contact sheets are made afterwards by Tools/Model/qf64_sheets.py).
"""
import bpy, sys, os, math
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
ROOT = argv[0]
ONLY = argv[1:]
SRC = os.path.join(ROOT, "Art", "Source", "qf64")
OUT = os.path.join(ROOT, "Docs", "Previews", "qf64")

# name: (vehicle length (longest horizontal side, m), [(rider fbx, rider height m or 0 = as exported)], note)
EXP = os.path.join(ROOT, "Art", "Export"); MIX = os.path.join(ROOT, "Art", "Mixamo")
JOBS = {
    "tunneler_rig":      (5.2, [(os.path.join(EXP, "tunneler", "tunneler_v1.fbx"), 0)], "Tunneler"),
    "scree_bike":        (3.2, [(os.path.join(EXP, "scree", "scree_v1_rigged.fbx"), 1.90)], "a Scree"),
    "viper_bike":        (3.8, [(os.path.join(MIX, "viper", "viper_body_mixamo.fbx"), 2.3)], "Viper"),
    "nela_skimmer":      (3.6, [(os.path.join(MIX, "biavian", "biavian_body_mixamo.fbx"), 0)], "Nela"),
    "ratwing_jet":       (4.2, [(os.path.join(EXP, "ratwing", "ratwing_v1_rigged.fbx"), 1.5)], "Ratwing (GC scale)"),
    "panther_pod":       (1.3, [(os.path.join(EXP, "cat", "cat_v1_rigged.fbx"), 0)], "Panther"),
    "wormmaster_sled":   (5.0, [(os.path.join(EXP, "wormmaster", "wormmaster_v1_rigged.fbx"), 0)], "the Wormmaster"),
    "mars_tandem":       (4.4, [(os.path.join(MIX, "reptilian", "reptilian_body_mixamo.fbx"), 1.8), (os.path.join(MIX, "reptilian", "reptilian_body_mixamo.fbx"), 1.9)], "the Worker + the Caretaker"),
    "venus_flyer":       (0.7, [(os.path.join(EXP, "cat", "cat_v1_rigged.fbx"), 0)], "Panther (for scale; the flyer has no rider)"),
    "elarim_glider":     (3.8, [(os.path.join(EXP, "elarim", "elarim_v1_rigged.fbx"), 0)], "an Elarim"),
    "cetacean_aquarium": (5.0, [(os.path.join(EXP, "cetacean", "whale_v1_rigged.fbx"), -3.0)], "a young Cetacean (3 m long)"),
    "machinist_rig":     (4.6, [(os.path.join(MIX, "machinist", "machinist_body_mixamo.fbx"), 2.6)], "the Machinist (GC scale 2.6 m)"),
}


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def bounds(objs):
    mn = Vector((1e9, 1e9, 1e9)); mx = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        if o.type != "MESH": continue
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
    return mn, mx


def root_of(new):
    r = bpy.data.objects.new("root", None); bpy.context.scene.collection.objects.link(r)
    for o in new:
        if o.parent is None: o.parent = r
    return r


def grey_materials(objs, clay=None):
    """Every base colour through RGB-to-BW (the game's monochrome look); emission too. No texture = the clay grey."""
    for o in objs:
        if o.type != "MESH": continue
        if not o.data.materials and clay is not None:
            o.data.materials.append(clay); continue
        for i, m in enumerate(o.data.materials):
            if m is None or not m.use_nodes:
                if clay is not None: o.data.materials[i] = clay
                continue
            nt = m.node_tree
            for n in list(nt.nodes):
                if n.type != "BSDF_PRINCIPLED": continue
                for sock in ("Base Color", "Emission"):
                    s = n.inputs.get(sock)
                    if s is None: continue
                    if s.is_linked:
                        src = s.links[0].from_socket
                        bw = nt.nodes.new("ShaderNodeRGBToBW"); nt.links.new(src, bw.inputs[0]); nt.links.new(bw.outputs[0], s)
                    elif sock == "Base Color":
                        c = s.default_value; l = 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]; s.default_value = (l, l, l, 1)


def main():
    names = ONLY or list(JOBS)
    for name in names:
        glb = os.path.join(SRC, name, name + "_meshy.glb")
        if not os.path.exists(glb): print("missing", glb); continue
        clear()
        sc = bpy.context.scene
        clay = bpy.data.materials.new("clay"); clay.use_nodes = True
        clay.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.45, 0.45, 0.45, 1)
        clay.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.6
        # the vehicle
        before = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath=glb)
        veh = [o for o in bpy.data.objects if o not in before]
        vroot = root_of(veh); bpy.context.view_layer.update()
        mn, mx = bounds(veh); size = mx - mn
        L, riders, who = JOBS[name]
        k = L / max(size.x, size.y)
        vroot.scale = (k, k, k); bpy.context.view_layer.update()
        mn, mx = bounds(veh); c = (mn + mx) / 2
        vroot.location = (-c.x, -c.y, -mn.z); bpy.context.view_layer.update()
        mn, mx = bounds(veh); vsize = mx - mn
        pivot = bpy.data.objects.new("pivot", None); bpy.context.scene.collection.objects.link(pivot); vroot.parent = pivot
        grey_materials(veh, clay)
        # the riders, standing beside it (rest pose), on the ground
        x = math.hypot(vsize.x, vsize.y) / 2 + 0.5; lines = [f"{name}: vehicle {vsize.x:.2f} x {vsize.y:.2f} x {vsize.z:.2f} m (scaled x{k:.3f} from Meshy)"]
        for fbx, h in riders:
            if not os.path.exists(fbx): lines.append("rider missing " + fbx); continue
            before = set(bpy.data.objects)
            bpy.ops.import_scene.fbx(filepath=fbx, automatic_bone_orientation=True)
            rid = [o for o in bpy.data.objects if o not in before]
            rroot = root_of(rid); bpy.context.view_layer.update()
            rmn, rmx = bounds(rid); rs = rmx - rmn
            if h > 0: s = h / max(rs.z, 1e-3)
            elif h < 0: s = -h / max(rs.x, rs.y, 1e-3)      # a length (the whale)
            else: s = 1.0
            rroot.scale = (s, s, s); bpy.context.view_layer.update()
            rmn, rmx = bounds(rid); rc = (rmn + rmx) / 2
            rroot.location = (x - rmn.x, -rc.y, -rmn.z); bpy.context.view_layer.update()
            rmn, rmx = bounds(rid); x = rmx.x + 0.3
            grey_materials(rid, clay)
            lines.append(f"  rider {os.path.basename(fbx)}: {rmx.x - rmn.x:.2f} x {rmx.y - rmn.y:.2f} x {rmx.z - rmn.z:.2f} m")
        # ground, light, camera
        bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, 0))
        g = bpy.context.object; gm = bpy.data.materials.new("ground"); gm.use_nodes = True
        gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.2, 0.2, 0.2, 1); g.data.materials.append(gm)
        w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.32, 0.32, 0.32, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.8
        sun = bpy.data.lights.new("sun", "SUN"); sun.energy = 3.2; so = bpy.data.objects.new("sun", sun); sc.collection.objects.link(so); so.rotation_euler = (math.radians(50), math.radians(10), math.radians(-35))
        allo = [o for o in bpy.data.objects if o.type == "MESH" and o != g]
        amn, amx = bounds(allo); ac = (amn + amx) / 2; ext = max((amx - amn).x, (amx - amn).y, (amx - amn).z * 1.4)
        cam = bpy.data.cameras.new("cam"); cam.lens = 50; co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co
        tgt = bpy.data.objects.new("tgt", None); sc.collection.objects.link(tgt); tgt.location = (ac.x, ac.y, ac.z * 0.8)
        tr = co.constraints.new("TRACK_TO"); tr.target = tgt; tr.track_axis = "TRACK_NEGATIVE_Z"; tr.up_axis = "UP_Y"
        sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 32; sc.eevee.use_soft_shadows = True; sc.eevee.use_gtao = True
        sc.render.resolution_x = 768; sc.render.resolution_y = 512; sc.render.film_transparent = False
        sc.view_settings.view_transform = "Standard"
        d = os.path.join(OUT, name); os.makedirs(d, exist_ok=True)
        dist = ext * 1.25 + 0.6
        for i in range(8):
            # the vehicle turns; the rider stays beside it (the camera orbits the vehicle only would hide the rider half the time)
            pivot.rotation_euler = (0, 0, math.radians(i * 45))
            bpy.context.view_layer.update()
            co.location = (ac.x + dist * 0.35, ac.y - dist, ac.z + dist * 0.42)
            sc.render.filepath = os.path.join(d, f"{name}_tt_{i:02d}.png")
            bpy.ops.render.render(write_still=True)
        open(os.path.join(d, name + "_sizes.txt"), "w").write("\n".join(lines + [f"beside: {who}"]) + "\n")
        print("\n".join(lines))


main()
