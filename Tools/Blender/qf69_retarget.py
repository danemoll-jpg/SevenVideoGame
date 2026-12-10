"""Shared helpers: import the machinist, retarget a Mixamo clip onto it by world-space rotation deltas from the T-pose
(close to what Unity's Humanoid does between two T-posed rigs), render ortho views."""
import bpy, os, math
from mathutils import Vector, Matrix

def load_target(fbx):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fbx)
    arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    mesh = [o for o in bpy.data.objects if o.type == 'MESH'][0]
    return arm, mesh

def load_source(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    src = [o for o in new if o.type == 'ARMATURE'][0]
    for o in new:
        if o is not src: bpy.data.objects.remove(o, do_unlink=True)
    src.location.x += 50
    return src

def order(arm):
    out = []
    def walk(b):
        out.append(b.name)
        for c in b.children: walk(c)
    for b in arm.data.bones:
        if b.parent is None: walk(b)
    return out

def retarget(src, tgt, frame):
    sc = bpy.context.scene
    sc.frame_set(frame)
    names = [n for n in order(tgt) if n in src.pose.bones]
    for pb in tgt.pose.bones: pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    sw = src.matrix_world.to_quaternion(); tw = tgt.matrix_world.to_quaternion()
    for n in names:
        sp = src.pose.bones[n]; tp = tgt.pose.bones[n]
        sr = sw @ sp.matrix.to_quaternion(); srest = sw @ src.data.bones[n].matrix_local.to_quaternion()
        delta = sr @ srest.inverted()
        trest = tw @ tgt.data.bones[n].matrix_local.to_quaternion()
        want = tw.inverted() @ (delta @ trest)
        bpy.context.view_layer.update()
        head = tp.matrix.translation.copy()
        tp.matrix = Matrix.LocRotScale(head, want, Vector((1, 1, 1)))
        bpy.context.view_layer.update()

def setup_render(res=(520, 720)):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'OBJECT'
    sc.display.shading.show_cavity = True
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.world = bpy.data.worlds.new("w"); sc.world.color = (0.22, 0.22, 0.22)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'
    return cam

def shoot(cam, path, view, ortho=4.6, centre=(0, 0, 2.1)):
    sc = bpy.context.scene
    c = Vector(centre)
    d = {"front": Vector((0, -1, 0)), "back": Vector((0, 1, 0)), "side": Vector((1, 0, 0))}[view]
    cam.data.ortho_scale = ortho
    cam.location = c + d * 12
    cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)

def _dir(arm, n, posed):
    b = arm.data.bones[n]
    kids = [c for c in b.children]
    if not kids: return None
    pref = [c for c in kids if any(k in c.name for k in ("Spine", "Neck", "Head", "Arm", "ForeArm", "Hand", "Leg", "Foot", "Toe"))]
    c = (pref or kids)[0]
    if posed:
        h = arm.matrix_world @ arm.pose.bones[n].head; t = arm.matrix_world @ arm.pose.bones[c.name].head
    else:
        h = arm.matrix_world @ b.head_local; t = arm.matrix_world @ c.head_local
    d = t - h
    return d.normalized() if d.length > 1e-5 else None

def retarget_aim(src, tgt, frame):
    """Swing retarget: every bone of the target points where the source's posed bone points (world), from the target's T-pose."""
    sc = bpy.context.scene
    sc.frame_set(frame)
    bpy.context.view_layer.update()
    names = [n for n in order(tgt) if n in src.pose.bones]
    for pb in tgt.pose.bones: pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    tw = tgt.matrix_world.to_quaternion()
    for n in names:
        sd = _dir(src, n, True); td = _dir(tgt, n, False)
        if sd is None or td is None or n not in tgt.data.bones: continue
        trest = tw @ tgt.data.bones[n].matrix_local.to_quaternion()
        want = tw.inverted() @ (td.rotation_difference(sd) @ trest)
        tp = tgt.pose.bones[n]
        bpy.context.view_layer.update()
        head = tp.matrix.translation.copy()
        tp.matrix = Matrix.LocRotScale(head, want, Vector((1, 1, 1)))
        bpy.context.view_layer.update()

def snapshot(mesh):
    """A static copy of the deformed mesh (renders reliably), the original hidden."""
    dg = bpy.context.evaluated_depsgraph_get()
    ev = mesh.evaluated_get(dg)
    me = bpy.data.meshes.new_from_object(ev, preserve_all_data_layers=True, depsgraph=dg)
    o = bpy.data.objects.new("snap", me); o.matrix_world = mesh.matrix_world.copy()
    bpy.context.scene.collection.objects.link(o)
    mesh.hide_render = True
    return o

def unsnap(mesh, o):
    me = o.data; bpy.data.objects.remove(o, do_unlink=True); bpy.data.meshes.remove(me)
    mesh.hide_render = False
