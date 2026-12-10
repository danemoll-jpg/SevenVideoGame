"""QF69 (21): the Machinist's collar back + exhaust stacks were skinned to the HEAD bone. Before / after the re-weight
(head share -> Spine2 for everything head-weighted outside the helmet), in the T-pose, posed with his clips (swing
retarget) and with a head nod (the LookAt down at her / the kneel). Renders + STACKS UP numbers."""
import bpy, sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import qf69_retarget as R
from mathutils import Vector, Matrix, Quaternion
argv = sys.argv[sys.argv.index("--") + 1:]
fbx, out, clipdir, STATE = argv[0], argv[1], argv[2], argv[3]
os.makedirs(out, exist_ok=True)
HX, HBEHIND = 0.30, 0.217      # the helmet: |x| < 0.30 m and less than 0.217 m behind the head bone (model 4.0 m)

arm, mesh = R.load_target(fbx)
mw = mesh.matrix_world; me = mesh.data
vg = {g.name: g for g in mesh.vertex_groups}
gname = {g.index: g.name for g in mesh.vertex_groups}
head_y = (arm.matrix_world @ arm.data.bones["mixamorig:Head"].head_local).y
STACK = [v.index for v in me.vertices if (mw @ v.co).z > 3.745 and abs((mw @ v.co).x) > 0.25 and (mw @ v.co).y > 0.5]
col = me.color_attributes.new("c", 'FLOAT_COLOR', 'POINT')
ss = set(STACK)
for i in range(len(me.vertices)): col.data[i].color = (1, 1, 1, 1) if i in ss else (0.42, 0.42, 0.42, 1)
orig_w = {v.index: [(g.group, g.weight) for g in v.groups] for v in me.vertices}

def reweight(on):
    moved = 0
    sp = vg["mixamorig:Spine2"]; hd = vg["mixamorig:Head"]
    for v in me.vertices:
        if not on: continue
        w = mw @ v.co
        hw = sum(wt for gi, wt in orig_w[v.index] if gname[gi] == "mixamorig:Head")
        if hw <= 0: continue
        helmet = abs(w.x) < HX and (w.y - head_y) < HBEHIND
        if helmet: continue
        hd.remove([v.index])
        prev = sum(wt for gi, wt in orig_w[v.index] if gname[gi] == "mixamorig:Spine2")
        sp.add([v.index], prev + hw, 'REPLACE'); moved += 1
    return moved

def nod(deg):
    pb = arm.pose.bones["mixamorig:Head"]
    bpy.context.view_layer.update()
    m = arm.matrix_world @ pb.matrix
    rot = Quaternion(Vector((1, 0, 0)), math.radians(deg)) @ m.to_quaternion()
    m2 = Matrix.LocRotScale(m.translation, rot, Vector((1, 1, 1)))
    pb.matrix = arm.matrix_world.inverted() @ m2
    bpy.context.view_layer.update()

def measure():
    dg = bpy.context.evaluated_depsgraph_get()
    ev = mesh.evaluated_get(dg); m2 = ev.to_mesh()
    pts = [mesh.matrix_world @ m2.vertices[i].co for i in STACK]
    ev.to_mesh_clear()
    pb = arm.pose.bones
    sh = max((arm.matrix_world @ pb["mixamorig:LeftArm"].head).z, (arm.matrix_world @ pb["mixamorig:RightArm"].head).z)
    res = []
    for s in (1, -1):
        side = [p for p, i in zip(pts, STACK) if (mw @ me.vertices[i].co).x * s > 0]
        top = sorted(side, key=lambda p: -p.z)[:12]
        res.append(sum(p.z for p in top) / len(top) - sh)
    hdp = arm.matrix_world @ pb["mixamorig:Head"].head
    front = min((p.y for p in pts)) - hdp.y
    return min(res), front

base = {pb.name: pb.matrix_basis.copy() for pb in arm.pose.bones}
NMOVED = reweight(STATE == "after"); me.update()
poses = [("tpose", None, 0), ("idle", "tunneler/tunneler_idle.fbx@0.5", 0), ("walk", "tunneler/tunneler_walk.fbx@0.3", 0),
         ("attack", "tunneler/tunneler_swipe.fbx@0.45", 0), ("head_down_to_her", "tunneler/tunneler_idle.fbx@0.5", 40),
         ("knocked_down_nod", "YBot/ybot_dazed.fbx@0.5", 60)]
cam = R.setup_render((300, 400))
bpy.context.scene.display.shading.color_type = 'VERTEX'
log = []
for label, clip, nd in poses:
    src = None
    if clip:
        p, fr = clip.split("@"); src = R.load_source(os.path.join(clipdir, p))
        act = src.animation_data.action; f0, f1 = act.frame_range
        R.retarget_aim(src, arm, int(f0 + (f1 - f0) * float(fr)))
    else:
        for pb in arm.pose.bones: pb.matrix_basis = base[pb.name]
    if nd: nod(nd)
    for state in (STATE,):
        n = NMOVED
        bpy.context.view_layer.update()
        margin, front = measure()
        log.append(f"STACKS UP (QF69 21) {state:6s} {label:18s}: stack tops {margin:+.2f} m vs the shoulder bones (must be > 0), the stacks' most forward point {front:+.2f} m vs the head bone (+ = behind)" + (f"  [{n} vertices head -> Spine2]" if state == "after" else ""))
        sn = R.snapshot(mesh)
        for v in ("front", "side", "back"):
            R.shoot(cam, os.path.join(out, f"{state}_{label}_{v}.png"), v, ortho=4.8, centre=(0, 0.1, 2.15))
        R.unsnap(mesh, sn)
    if src: bpy.data.objects.remove(src, do_unlink=True)
with open(os.path.join(out, f"stacks_up_{STATE}.txt"), "w") as f: f.write("\n".join(log) + "\n")
print("\n".join(log))
