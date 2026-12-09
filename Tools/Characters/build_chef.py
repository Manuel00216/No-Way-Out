"""Build the free chef draft. Run with Blender 4.5 --background --python this_file -- --source DIR --project DIR.

The original turnaround is used as a texture without changing its pixels.
MakeHuman hm08 anatomy, morphs, default rig and weights are CC0; see the included credits.
This is an editable first reconstruction, not a claim of exact photographic likeness.
"""
import argparse
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector, Quaternion, Matrix


def arguments():
    parser = argparse.ArgumentParser()
    parser.add_argument('--source', required=True)
    parser.add_argument('--project', required=True)
    parser.add_argument('--render-only', action='store_true')
    return parser.parse_args(sys.argv[sys.argv.index('--') + 1:])


A = arguments()
SOURCE = Path(A.source)
PROJECT = Path(A.project)
OUT = PROJECT / 'ArtSource/Characters/Chef'
UNITY = PROJECT / 'Assets/Game/Characters/Chef'
REVIEW = PROJECT / 'Docs/Media/ChefCharacterReview'
for directory in (OUT, UNITY / 'Models', REVIEW):
    directory.mkdir(parents=True, exist_ok=True)
REFERENCE = PROJECT / 'Docs/Media/CannibalReferences/chef-turnaround.png'

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1
scene.render.fps = 30
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 12
scene.cycles.use_denoising = True
scene.render.resolution_x = 820
scene.render.resolution_y = 1080
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
scene.view_settings.view_transform = 'AgX'
scene.render.film_transparent = False
world = bpy.data.worlds.new('Studio world')
scene.world = world
world.use_nodes = True
world.node_tree.nodes['Background'].inputs['Color'].default_value = (.075, .09, .12, 1)
world.node_tree.nodes['Background'].inputs['Strength'].default_value = .45

# Preserve the original mesh indices for the CC0 skeleton and weights.
raw = []
faces = []
group = ''
for line in (SOURCE / 'base.obj').read_text().splitlines():
    fields = line.split()
    if not fields:
        continue
    if fields[0] == 'v':
        raw.append(Vector(tuple(map(float, fields[1:4]))))
    elif fields[0] == 'g':
        group = fields[1]
    elif fields[0] == 'f' and group == 'body':
        faces.append([int(x.split('/')[0]) - 1 for x in fields[1:]])
for filename in ('asian-female-young.target', 'universal-female-young-averagemuscle-averageweight.target'):
    for line in (SOURCE / filename).read_text().splitlines():
        if line.strip() and not line.lstrip().startswith('#'):
            fields = line.split()
            raw[int(fields[0])] += Vector(tuple(map(float, fields[1:4])))
used = {i for f in faces for i in f}
floor = min(raw[i].y for i in used)
height = max(raw[i].y for i in used) - floor
SCALE = 1.70 / height
vertices = [Vector((v.x * SCALE, -v.z * SCALE, (v.y - floor) * SCALE)) for v in raw]
rig_spec = json.loads((SOURCE / 'default.mhskel').read_text())
weight_spec = json.loads((SOURCE / 'default_weights.mhw').read_text())['weights']
vertex_weights = [{} for _ in vertices]
for name, values in weight_spec.items():
    for index, weight in values:
        if index < len(vertices) and weight > 0:
            vertex_weights[index][name] = weight


def joint(name):
    indices = rig_spec['joints'][name]
    return sum((vertices[i] for i in indices), Vector()) / len(indices)


arm_data = bpy.data.armatures.new('Chef anatomical skeleton')
arm = bpy.data.objects.new('ChefCannibal', arm_data)
scene.collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
arm.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for name, spec in rig_spec['bones'].items():
    bone = arm_data.edit_bones.new(name)
    bone.head = joint(spec['head'])
    bone.tail = joint(spec['tail'])
    if (bone.tail - bone.head).length < .0001:
        bone.tail.z += .005
    bone.align_roll(Vector((0, -1, 0)))
for name, spec in rig_spec['bones'].items():
    if spec['parent']:
        arm_data.edit_bones[name].parent = arm_data.edit_bones[spec['parent']]
for name, x in (('apron.C', 0), ('apron.L', .13), ('apron.R', -.13)):
    bone = arm_data.edit_bones.new(name)
    bone.head = (x, -.15, .91)
    bone.tail = (x, -.19, .56)
    bone.parent = arm_data.edit_bones['root']
bpy.ops.object.mode_set(mode='OBJECT')
arm.show_in_front = True
for bone in arm.pose.bones:
    bone.rotation_mode = 'QUATERNION'
print('ANATOMY', len(vertices), 'vertices', len(faces), 'body quads', 'scale', SCALE,
      'bones', len(arm_data.bones), flush=True)
for name in ('root', 'head', 'jaw', 'upperarm01.L', 'lowerarm01.L', 'wrist.L', 'upperleg01.L', 'lowerleg01.L', 'foot.L'):
    if name in arm_data.bones:
        print('JOINT', name, tuple(arm_data.bones[name].head_local), tuple(arm_data.bones[name].tail_local), flush=True)

image = bpy.data.images.load(str(REFERENCE))
image.name = 'Owner original chef turnaround'
image.pack()


def material(name, color, roughness=.65, metallic=0, textured=False, gain=1):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    shader = nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Roughness'].default_value = roughness
    shader.inputs['Metallic'].default_value = metallic
    if textured:
        tex = nodes.new('ShaderNodeTexImage')
        tex.image = image
        tex.interpolation = 'Linear'
        tex.extension = 'EXTEND'
        # A direct texture connection survives FBX/GLB material export.
        links.new(tex.outputs['Color'], shader.inputs['Base Color'])
    noise = nodes.new('ShaderNodeTexNoise')
    noise.inputs['Scale'].default_value = 185 if 'skin' in name.lower() else 95
    noise.inputs['Detail'].default_value = 2
    bump = nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value = .12
    bump.inputs['Distance'].default_value = .0005
    links.new(noise.outputs['Fac'], bump.inputs['Height'])
    links.new(bump.outputs['Normal'], shader.inputs['Normal'])
    return mat


skin = material('Chef skin - original face and hand reference', (.45, .30, .25), .58, textured=True, gain=1.35)
cloth = material('Chef black uniform - reference projection', (.025, .023, .025), .8, textured=True, gain=1.4)
apron_mat = material('Bloodstained apron - original reference', (.62, .54, .51), .86, textured=True, gain=1.1)
black = material('Black woven cloth', (.004, .004, .006), .9)
shoe = material('Black leather shoes', (.018, .016, .019), .39)
red = material('Deep red sash and hat piping', (.18, .009, .016), .73)
metal = material('Antique silver chef buttons', (.27, .26, .24), .32, .65)
hair_mat = material('Dark brown hair', (.006, .003, .002), .8)
eye_white = material('Pale sclera', (.49, .45, .40), .23)
iris_mat = material('Pale grey iris', (.29, .30, .27), .22)
pupil_mat = material('Black pupils', (.005, .003, .003), .18)
mouth_mat = material('Dark oral cavity', (.025, .001, .003), .55)
hand_skin = material('Pale skin and dried blood on hands', (.40, .25, .21), .72)
side_skin = material('Face sides and neck skin', (.32, .22, .19), .66)
hn = hand_skin.node_tree.nodes.new('ShaderNodeTexNoise')
hn.inputs['Scale'].default_value = 18
hn.inputs['Detail'].default_value = 3
hr = hand_skin.node_tree.nodes.new('ShaderNodeValToRGB')
hr.color_ramp.elements[0].position = .40
hr.color_ramp.elements[0].color = (.08, .002, .004, 1)
hr.color_ramp.elements[1].position = .57
hr.color_ramp.elements[1].color = (.42, .27, .23, 1)
hand_skin.node_tree.links.new(hn.outputs['Fac'], hr.inputs[0])
hand_skin.node_tree.links.new(hr.outputs[0], hand_skin.node_tree.nodes['Principled BSDF'].inputs['Base Color'])


def project_uv(pos, normal, tag='body'):
    # Pixel coordinates come directly from the unmodified 1536 x 1024 sheet.
    # Stance mapping is approximate; fine likeness remains an art-review task.
    x, y, z = pos
    sy = 1000 - z * 529
    if tag == 'head':
        if z >= 1.5881:
            sy = 136 - (z - 1.5881) * 400
        elif z >= 1.514:
            sy = 136 + (1.5881 - z) * (38 / .0741)
        else:
            sy = 174 + (1.514 - z) * 420
        # Frontal skin uses the same frontal reference continuously, avoiding
        # discontinuities where small nose/cheek polygons change normal direction.
        half_width = 42 if sy < 142 else 35 if sy < 158 else 27 if sy < 180 else 17
        return ((234 + max(-half_width, min(half_width, x * 590))) / 1536,
                max(.001, min(.999, 1 - sy / 1024)))
    elif tag == 'jacket':
        sy = 395 - (z - .92) * 353
    elif tag == 'trousers':
        sy = 960 - (z - .12) * 300
    if tag == 'apron':
        sx = 234 + x * 535
        sy = 685 - (z - .55) * 635
    elif normal.y > .35:
        sx = 977 - x * 529
    elif abs(normal.x) > .75 and abs(normal.y) < .58:
        sx = 609 + y * 529
    else:
        sx = 234 + x * 529
    return (max(.001, min(.999, sx / 1536)), max(.001, min(.999, 1 - sy / 1024)))


models = []


def mesh_obj(name, verts, polys, mat, weights=None, source_ids=None, tag='body'):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], polys)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj['projection_region'] = tag
    for poly in mesh.polygons:
        poly.use_smooth = True
    uv = mesh.uv_layers.new(name='Reference UV')
    for poly in mesh.polygons:
        for loop_index in poly.loop_indices:
            i = mesh.loops[loop_index].vertex_index
            uv.data[loop_index].uv = project_uv(Vector(verts[i]), poly.normal, tag)
    obj.parent = arm
    if weights is not None:
        groups = {}
        for i, values in enumerate(weights):
            total = sum(values.values()) or 1
            for bn, w in values.items():
                if bn not in arm_data.bones:
                    continue
                if bn not in groups:
                    groups[bn] = obj.vertex_groups.new(name=bn)
                groups[bn].add([i], w / total, 'REPLACE')
        modifier = obj.modifiers.new('Anatomical skinning', 'ARMATURE')
        modifier.object = arm
        modifier.use_deform_preserve_volume = True
    if source_ids is not None:
        obj['source_vertex_indices'] = source_ids
    models.append(obj)
    return obj


def part(name, face_selection, mat, offset=0, tag='body'):
    indices = sorted({i for f in face_selection for i in f})
    remap = {old: i for i, old in enumerate(indices)}
    normals = [Vector() for _ in vertices]
    if offset:
        for face in faces:
            normal = (vertices[face[1]] - vertices[face[0]]).cross(vertices[face[2]] - vertices[face[0]]).normalized()
            for i in face:
                normals[i] += normal
    points = []
    for i in indices:
        v = vertices[i].copy()
        if offset:
            v += normals[i].normalized() * offset
            v += normals[i].normalized() * (.0011 * math.sin(v.z * 115 + v.x * 41))
        if tag == 'jacket' and 1.14 < v.z < 1.385 and abs(v.x) < .17 and v.y < -.177:
            v.y = -.177 + .001 * math.sin(v.z * 140)
        points.append(v)
    return mesh_obj(name, points, [[remap[i] for i in f] for f in face_selection], mat,
                    [vertex_weights[i] for i in indices], indices, tag)


def arm_region(face):
    values = collections_sum(vertex_weights[i] for i in face)
    return sum(v for k, v in values.items() if k.startswith(('upperarm', 'lowerarm')))


def collections_sum(items):
    result = {}
    for entry in items:
        for k, v in entry.items():
            result[k] = result.get(k, 0) + v
    return result


skin_faces, jacket_faces, trouser_faces, shoe_faces = [], [], [], []
for f in faces:
    center = sum((vertices[i] for i in f), Vector()) / len(f)
    weights = collections_sum(vertex_weights[i] for i in f)
    hand_weight = sum(w for k, w in weights.items() if k.startswith(('finger', 'metacarpal', 'wrist')))
    arm_weight = sum(w for k, w in weights.items() if k.startswith(('upperarm', 'lowerarm')))
    # The cropped sleeve terminates above the wrist. Forearms and hands retain skin geometry.
    if center.z > 1.465 or hand_weight > 1.25 or (arm_weight > 1 and abs(center.x) > .405):
        skin_faces.append(f)
    elif center.z < .125:
        shoe_faces.append(f)
    elif center.z < .90:
        trouser_faces.append(f)
    else:
        jacket_faces.append(f)
head_faces = [f for f in skin_faces if sum(vertices[i].z for i in f) / len(f) > 1.465]
hand_faces = [f for f in skin_faces if f not in head_faces]
body = part('Exposed face and neck', head_faces, skin, tag='head')
body.data.materials.append(side_skin)
for poly in body.data.polygons:
    center = sum((body.data.vertices[i].co for i in poly.vertices), Vector()) / len(poly.vertices)
    if center.z < 1.485 or poly.normal.y > -.20 or abs(center.x) > .070:
        poly.material_index = 1
hands = part('Forearms and articulated hands', hand_faces, hand_skin)
jacket = part('Tailored double-breasted chef jacket', jacket_faces, cloth, .014, tag='jacket')
pants = part('Chef trousers', trouser_faces, cloth, .011, tag='trousers')


def rigid(obj, bone):
    if obj.parent:
        obj.parent = None
    matrix = obj.matrix_world.copy()
    obj.parent = arm
    obj.parent_type = 'BONE'
    obj.parent_bone = bone
    obj.matrix_world = matrix
    if obj not in models:
        models.append(obj)
    for poly in getattr(obj.data, 'polygons', []):
        poly.use_smooth = True
    return obj


def ellipsoid(name, center, size, mat, bone, segments=24, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(mat)
    return rigid(obj, bone)


def tube(name, points, radius, mat, bone):
    curve = bpy.data.curves.new(name, 'CURVE')
    curve.dimensions = '3D'
    curve.resolution_u = 3
    curve.bevel_depth = radius
    curve.bevel_resolution = 2
    spline = curve.splines.new('POLY')
    spline.points.add(len(points) - 1)
    for p, xyz in zip(spline.points, points):
        p.co = (*xyz, 1)
    obj = bpy.data.objects.new(name, curve)
    scene.collection.objects.link(obj)
    obj.data.materials.append(mat)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.convert(target='MESH')
    obj = bpy.context.object
    obj.select_set(False)
    return rigid(obj, bone)


def band(name, z, rx, ry, height, mat, bone='root', center_y=0):
    verts, polys = [], []
    count = 72
    for level in range(3):
        for i in range(count):
            t = math.tau * i / count
            verts.append((rx * math.cos(t), center_y + ry * math.sin(t), z + (level / 2 - .5) * height))
    for j in range(2):
        for i in range(count):
            a = j * count + i
            b = j * count + (i + 1) % count
            polys.append((a, b, b + count, a + count))
    obj = mesh_obj(name, verts, polys, mat, [{bone: 1}] * len(verts))
    return obj


# Clothing details use real geometry and inherit the appropriate skeletal motion.
band('Red waist sash', 1.012, .166, .15, .052, red, center_y=-.035)
for side in (-1, 1):
    for row in range(5):
        z = 1.405 - row * .062
        y = -.207 if z < 1.22 else -.182
        ellipsoid('Chef silver button', (side * .065, y, z), (.007, .003, .007), metal, 'spine02', 16, 8)
    tube('Double-breasted seam', [(side * (.09 - .015 * j / 12), -.153, 1.43 - j * .035) for j in range(13)], .0018, black, 'spine02')
band('Standing chef collar', 1.471, .065, .079, .053, black, 'neck01', -.035)

# Separate apron bones permit cloth follow-through without a costly cloth simulation.
av, af, aw = [], [], []
cols, rows = 24, 34
for j in range(rows + 1):
    t = j / rows
    z = 1.002 - t * .452
    width = .151 + .041 * math.sin(t * math.pi * .5)
    for i in range(cols + 1):
        u = i / cols * 2 - 1
        x = width * u
        y = -.124 - .034 * t + .009 * math.sin(u * 4 * math.pi + .3) * t
        y -= .008 * (1 - u * u)
        candidates = [v.y for v in vertices[:13380] if abs(v.z - z) < .025 and abs(v.x - x) < .035]
        if candidates:
            y = min(y, min(candidates) - .024)
        av.append((x, y, z))
        lower = min(1, t * 1.8)
        lr = min(1, abs(u) * 1.3)
        d = {'root': 1 - lower, 'apron.C': lower * (1 - lr)}
        d['apron.L' if u > 0 else 'apron.R'] = lower * lr
        aw.append(d)
for j in range(rows):
    for i in range(cols):
        a = j * (cols + 1) + i
        af.append((a, a + 1, a + cols + 2, a + cols + 1))
apron = mesh_obj('Bloodstained cloth apron', av, af, apron_mat, aw, tag='apron')
solid = apron.modifiers.new('Apron fabric thickness', 'SOLIDIFY')
solid.thickness = .0015
for x in (-.04, .04):
    tube('Back sash bow', [(x + .034 * math.cos(t), .125 + .007 * math.sin(t), 1.012 + .022 * math.sin(t)) for t in [i * math.tau / 30 for i in range(31)]], .007, red, 'root')
    tube('Back sash loose tie', [(x, .13, 1.002), (x * 1.4, .14, .932), (x * 1.15, .15, .872)], .012, red, 'root')

# Continuous hairline rather than a ragged selection of scalp faces.
hc, hcf = [], []
for j in range(21):
    for i in range(73):
        phi = i / 72 * math.tau
        back = (math.sin(phi) + 1) / 2
        limit = 1.05 + 1.25 * back
        theta = .015 + (j / 20) * limit
        hc.append((.092 * math.sin(theta) * math.cos(phi),
                   -.025 + .105 * math.sin(theta) * math.sin(phi), 1.615 + .101 * math.cos(theta)))
for j in range(20):
    for i in range(72):
        a = j * 73 + i
        hcf.append((a, a + 1, a + 74, a + 73))
hair = mesh_obj('Swept dark hair cap', hc, hcf, hair_mat, [{'head': 1}] * len(hc))
ellipsoid('Pinned hair bun', (0, .105, 1.622), (.057, .042, .051), hair_mat, 'head', 32, 18)
for n in range(13):
    tube('Bun spiral strand', [(.053 * math.cos(i * .14 + n * .3), .137 + .003 * math.sin(i * .14), 1.622 + .045 * math.sin(i * .14 + n * .3)) for i in range(46)], .0009, hair_mat, 'head')

# Pleated toque, top cloth, lower cuff and the reference's thin red hat piping.
hv, hf = [], []
segments = 96
hat_base = 1.686
for ring in range(7):
    t = ring / 6
    rx = .087 + .008 * math.sin(t * math.pi)
    ry = .103 + .007 * math.sin(t * math.pi)
    for i in range(segments):
        angle = math.tau * i / segments
        pleat = .0021 * math.cos(angle * 24) * math.sin(t * math.pi)
        hv.append(((rx + pleat) * math.cos(angle), (ry + pleat) * math.sin(angle), hat_base + t * .145))
for j in range(6):
    for i in range(segments):
        a = j * segments + i
        b = j * segments + (i + 1) % segments
        hf.append((a, b, b + segments, a + segments))
hf.append(tuple(range(6 * segments, 7 * segments)))
hat = mesh_obj('Pleated black chef toque', hv, hf, black, [{'head': 1}] * len(hv))
band('Chef hat cuff', hat_base + .011, .089, .105, .035, black, 'head')
band('Fine red hat piping', hat_base + .007, .090, .106, .0035, red, 'head')

# Separate eyeballs/irises provide real gaze controls instead of painted-only eyes.
for side in ('L', 'R'):
    eye = arm_data.bones['eye.' + side].head_local.copy()
    ellipsoid('Eyeball.' + side, eye, (.0118, .0118, .0118), eye_white, 'eye.' + side, 24, 12)
    center = eye + Vector((0, -.0116, 0))
    ellipsoid('Iris.' + side, center, (.0046, .0012, .0046), iris_mat, 'eye.' + side, 20, 10)
    ellipsoid('Pupil.' + side, center + Vector((0, -.0009, 0)), (.0021, .0006, .0021), pupil_mat, 'eye.' + side, 16, 8)
    ankle = arm_data.bones['foot.' + side].head_local.copy()
    boot = ankle + Vector((0, -.065, -.027))
    ellipsoid('Rounded leather shoe.' + side, boot, (.061, .133, .036), shoe, 'foot.' + side, 32, 14)
    ellipsoid('Shoe sole.' + side, boot + Vector((0, 0, -.027)), (.062, .133, .014), black, 'foot.' + side, 32, 10)
    ellipsoid('Shoe ankle upper.' + side, ankle + Vector((0, -.010, .035)), (.048, .060, .059), shoe, 'foot.' + side, 24, 12)
    for j in range(5):
        y = ankle.y - .02 - j * .013
        tube('Shoe lace.' + side, [(ankle.x - .026, y, .112 - j * .006), (ankle.x + .026, y - .006, .112 - j * .006)], .0012, black, 'foot.' + side)
    elbow = arm_data.bones['lowerarm01.' + side].head_local
    wrist = arm_data.bones['wrist.' + side].head_local
    center = elbow.lerp(wrist, .61)
    direction = (wrist - elbow).normalized()
    tangent = direction.cross(Vector((0, 0, 1))).normalized()
    bitangent = direction.cross(tangent).normalized()
    ring = [center + tangent * (.043 * math.cos(t)) + bitangent * (.043 * math.sin(t)) for t in [i * math.tau / 48 for i in range(49)]]
    tube('Folded black sleeve cuff.' + side, ring, .008, black, 'lowerarm01.' + side)
ellipsoid('Oral cavity', (0, -.132, 1.497), (.027, .012, .012), mouth_mat, 'jaw', 24, 12)


def reset_pose():
    for pb in arm.pose.bones:
        pb.location = (0, 0, 0)
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.scale = (1, 1, 1)


def rotate(name, x=0, y=0, z=0):
    pb = arm.pose.bones.get(name)
    if not pb:
        return
    rest = pb.bone.matrix_local.to_quaternion()
    q = Quaternion((1, 0, 0), math.radians(x)) @ Quaternion((0, 1, 0), math.radians(y)) @ Quaternion((0, 0, 1), math.radians(z))
    pb.rotation_quaternion = rest.inverted() @ q @ rest


def pose_arms(phase, running=False):
    for side, sign in (('L', 1), ('R', -1)):
        swing = math.sin(phase + (0 if sign == 1 else math.pi))
        rotate('upperarm01.' + side, x=swing * (34 if running else 15) - (8 if running else 0), y=sign * 40)
        rotate('lowerarm01.' + side, x=-(61 if running else 13) - swing * (9 if running else 5))
        for finger in range(1, 6):
            for segment in range(1, 4):
                rotate(f'finger{finger}-{segment}.{side}', x=10 if finger == 1 else (14 if segment == 1 else 24))


def aim_bone(name, child_name, target):
    bpy.context.view_layer.update()
    pb = arm.pose.bones[name]
    current = arm.pose.bones[child_name].head - pb.head
    delta = current.rotation_difference(target - pb.head)
    m = delta.to_matrix().to_4x4() @ pb.matrix
    m.translation = pb.head
    pb.matrix = m


def leg_ik(side, foot_target):
    upper = 'upperleg01.' + side
    lower = 'lowerleg01.' + side
    foot = 'foot.' + side
    bpy.context.view_layer.update()
    hip = arm.pose.bones[upper].head.copy()
    a = (arm_data.bones[lower].head_local - arm_data.bones[upper].head_local).length
    b = (arm_data.bones[foot].head_local - arm_data.bones[lower].head_local).length
    vector = foot_target - hip
    d = min(vector.length, a + b - .0001)
    direction = vector.normalized()
    pole = Vector((0, -1, 0))
    pole = (pole - direction * pole.dot(direction)).normalized()
    along = (a * a - b * b + d * d) / (2 * d)
    knee = hip + direction * along + pole * math.sqrt(max(.00001, a * a - along * along))
    aim_bone(upper, lower, knee)
    aim_bone(lower, foot, foot_target)
    bpy.context.view_layer.update()
    pb = arm.pose.bones[foot]
    m = arm_data.bones[foot].matrix_local.copy()
    m.translation = pb.head
    pb.matrix = m


def locomotion(t, running=False):
    phase = t * math.tau
    pose_arms(phase, running)
    root = arm.pose.bones['root']
    offset = Vector((math.sin(phase) * .006, 0, (-.15 if running else -.085) + abs(math.sin(phase)) * (.018 if running else .010)))
    root.location = root.bone.matrix_local.to_quaternion().inverted() @ offset
    rotate('spine05', x=11 if running else 3, z=math.sin(phase) * 2)
    rotate('spine02', z=-math.sin(phase) * 3)
    rotate('head', x=-3 if running else -1, z=math.sin(phase + .4) * 2)
    for side, offset in (('L', 0), ('R', .5)):
        f = (t + offset) % 1
        stance = .42 if running else .58
        stride = .43 if running else .31
        neutral = arm_data.bones['foot.' + side].head_local.copy()
        if f < stance:
            position = -stride + (2 * stride) * f / stance
            lift = 0
        else:
            u = (f - stance) / (1 - stance)
            ease = u * u * (3 - 2 * u)
            position = stride - 2 * stride * ease
            lift = math.sin(math.pi * u) * (.19 if running else .09)
        neutral.y += position
        neutral.z += lift
        leg_ik(side, neutral)
    apron_angles = []
    bpy.context.view_layer.update()
    for side in ('L', 'R'):
        knee = arm.pose.bones['lowerleg01.' + side].head
        rest = arm_data.bones['lowerleg01.' + side].head_local
        forward = max(0, rest.y - knee.y)
        angle = -math.degrees(math.atan2(forward + .045, .37))
        apron_angles.append(angle)
        rotate('apron.' + side, x=angle)
    rotate('apron.C', x=min(apron_angles) * .85)


def facial(t, action):
    rotate('jaw', x=(.3 + math.sin(t * math.tau) * .3) if action != 'Attack' else 7)
    for side, sign in (('L', 1), ('R', -1)):
        rotate('eye.' + side, x=math.sin(t * math.tau * .5) * 1.8, z=math.sin(t * math.tau) * 2)
    # Facial rig controls exist in the source skeleton; a blink closes the upper lid.
    blink = max(0, 1 - abs((t % 1) - .80) / .045)
    for name in ('orbicularis03.L', 'orbicularis03.R', 'oculi01.L', 'oculi01.R'):
        if name in arm.pose.bones:
            pb = arm.pose.bones[name]
            offset = Vector((0, 0, -.0035 * blink))
            pb.location = pb.bone.matrix_local.to_quaternion().inverted() @ offset


# Bake the owner-reference stance into UVs, not into the rig's rest pose.
reset_pose()
pose_arms(0)
bpy.context.view_layer.update()
depsgraph = bpy.context.evaluated_depsgraph_get()
for obj in (body, jacket, pants):
    evaluated = obj.evaluated_get(depsgraph)
    temp = evaluated.to_mesh()
    for poly in obj.data.polygons:
        for li in poly.loop_indices:
            index = obj.data.loops[li].vertex_index
            obj.data.uv_layers.active.data[li].uv = project_uv(temp.vertices[index].co, temp.polygons[poly.index].normal, obj['projection_region'])
    evaluated.to_mesh_clear()
reset_pose()

# Bake the locally authored blood pattern to a portable game texture.
bpy.ops.object.select_all(action='DESELECT')
hands.select_set(True)
bpy.context.view_layer.objects.active = hands
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(island_margin=.02)
bpy.ops.object.mode_set(mode='OBJECT')
hand_image = bpy.data.images.new('Chef hands skin and blood', width=1024, height=1024)
hand_node = hand_skin.node_tree.nodes.new('ShaderNodeTexImage')
hand_node.image = hand_image
hand_skin.node_tree.nodes.active = hand_node
scene.cycles.samples = 1
scene.render.bake.use_pass_direct = False
scene.render.bake.use_pass_indirect = False
scene.render.bake.use_pass_color = True
bpy.ops.object.bake(type='DIFFUSE')
texture_dir = UNITY / 'Textures'
texture_dir.mkdir(exist_ok=True)
hand_image.filepath_raw = str(texture_dir / 'ChefHands.png')
hand_image.file_format = 'PNG'
hand_image.save()
hand_image.pack()
hand_skin.node_tree.links.new(hand_node.outputs['Color'], hand_skin.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
scene.cycles.samples = 12

# Convert rigid accessories to weighted pieces and merge the render geometry.
# This retains the editable 166-bone skeleton while avoiding dozens of draw calls.
reset_pose()
bpy.context.view_layer.update()
for obj in models:
    if obj.parent_type == 'BONE':
        bone_name = obj.parent_bone
        world_matrix = obj.matrix_world.copy()
        obj.parent_type = 'OBJECT'
        obj.parent = arm
        obj.matrix_parent_inverse = Matrix.Identity(4)
        obj.data.transform(arm.matrix_world.inverted() @ world_matrix)
        obj.matrix_basis = Matrix.Identity(4)
        group = obj.vertex_groups.new(name=bone_name)
        group.add(list(range(len(obj.data.vertices))), 1, 'REPLACE')
        mod = obj.modifiers.new('Anatomical skinning', 'ARMATURE')
        mod.object = arm
    for mod in list(obj.modifiers):
        if mod.type == 'SOLIDIFY':
            bpy.ops.object.select_all(action='DESELECT')
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.ops.object.select_all(action='DESELECT')
for obj in models:
    obj.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
body = bpy.context.object
body.name = 'Chef skinned body uniform and accessories'
models = [body]

actions = []
for name, seconds in (('Idle', 3.0), ('Walk', .80), ('Run', .58), ('Search', 3.0), ('Attack', 1.1)):
    action = bpy.data.actions.new('Chef_' + name)
    action.use_fake_user = True
    arm.animation_data_create()
    arm.animation_data.action = action
    frame_count = round(seconds * 30)
    for frame in range(frame_count + 1):
        t = frame / frame_count
        reset_pose()
        if name in ('Walk', 'Run'):
            locomotion(t, name == 'Run')
        else:
            pose_arms(0)
            rotate('spine02', x=math.sin(t * math.tau) * .6)
            if name == 'Search':
                rotate('head', z=math.sin(t * math.tau) * 27, x=-3)
                rotate('neck01', z=math.sin(t * math.tau - .3) * 7)
            elif name == 'Attack':
                reach = math.sin(math.pi * t) ** 2
                for side, sign in (('L', 1), ('R', -1)):
                    rotate('upperarm01.' + side, x=-78 * reach, y=sign * (40 - 25 * reach))
                    rotate('lowerarm01.' + side, x=-18 + 13 * reach)
                rotate('spine05', x=14 * reach)
                rotate('head', x=-8 * reach)
        facial(t, name)
        for pb in arm.pose.bones:
            pb.keyframe_insert('rotation_quaternion', frame=frame + 1, group=pb.name)
            if pb.name == 'root' or pb.location.length > .00001 or pb.name.startswith(('oculi', 'orbicularis')):
                pb.keyframe_insert('location', frame=frame + 1, group=pb.name)
    actions.append((name, action, frame_count + 1))
    print('ACTION', name, frame_count + 1, flush=True)

arm.animation_data.action = actions[0][1]
scene.frame_start = 1
scene.frame_end = actions[0][2]
scene.frame_set(1)

# Neutral studio, distinct from the game's architecture.
studio = bpy.data.collections.new('Review studio - not exported')
scene.collection.children.link(studio)


def studio_obj(obj):
    for collection in list(obj.users_collection):
        collection.objects.unlink(obj)
    studio.objects.link(obj)
    return obj


bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -.012))
floor_obj = studio_obj(bpy.context.object)
floor_obj.name = 'Review ground'
floor_obj.data.materials.append(material('Review ground', (.08, .09, .105), .9))


def area(name, location, energy, size, color):
    data = bpy.data.lights.new(name, 'AREA')
    data.energy = energy
    data.shape = 'DISK'
    data.size = size
    data.color = color
    obj = bpy.data.objects.new(name, data)
    studio.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (Vector((0, 0, 1)) - obj.location).to_track_quat('-Z', 'Y').to_euler()


area('Large warm key', (2.4, -3.4, 3.3), 350, 3, (1, .91, .84))
area('Soft cool fill', (-2.6, -1.4, 2), 240, 2.8, (.72, .82, 1))
area('Rear rim', (.5, 2, 2.7), 420, 2.2, (.82, .88, 1))
camera_data = bpy.data.cameras.new('Chef review camera')
camera = bpy.data.objects.new('Chef review camera', camera_data)
studio.objects.link(camera)
scene.camera = camera
camera_data.type = 'ORTHO'
camera_data.ortho_scale = 2.12


def camera_at(position, target=(0, 0, .93)):
    camera.location = position
    camera.rotation_euler = (Vector(target) - camera.location).to_track_quat('-Z', 'Y').to_euler()


camera_at((2.4, -5, 1.25))
arm['draft_status'] = 'First free reconstruction; photographic likeness is not verified.'
arm['source'] = 'Owner chef-turnaround.png; CC0 MakeHuman anatomy/default rig/weights.'
arm['model_height_m'] = 1.85
arm['root_motion'] = 'In-place; navigation controls translation.'
bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True)
for obj in models:
    obj.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=str(UNITY / 'Models/ChefCannibal.fbx'), use_selection=True,
    object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, axis_forward='-Z', axis_up='Y',
    add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
    bake_anim_simplify_factor=0, path_mode='COPY', embed_textures=True, use_mesh_modifiers=True)
try:
    bpy.ops.export_scene.gltf(filepath=str(OUT / 'ChefCannibal.glb'), export_format='GLB',
        use_selection=True, export_animations=True, export_animation_mode='ACTIONS', export_yup=True)
except Exception as exc:
    print('GLB EXPORT WARNING', repr(exc), flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT / 'ChefCannibal.blend'))
summary = {'status': 'draft', 'character': 'chef', 'height_m': 1.85,
           'bones': len(arm_data.bones), 'mesh_objects': len(models),
           'vertices': sum(len(o.data.vertices) for o in models if o.type == 'MESH'),
           'polygons': sum(len(o.data.polygons) for o in models if o.type == 'MESH'),
           'actions': [{'name': n, 'frames': f, 'fps': 30} for n, _, f in actions],
           'source_appearance': str(REFERENCE.relative_to(PROJECT)),
           'photographic_likeness': 'unverified', 'unity_integration': 'staged FBX; not installed on gameplay patrols'}
(OUT / 'build-manifest.json').write_text(json.dumps(summary, indent=2))

views = [('chef-front', (0, -5, 1.02)), ('chef-three-quarter', (2.4, -5, 1.25)),
         ('chef-side', (5, 0, 1.03)), ('chef-rear', (0, 5, 1.03))]
for name, position in views:
    camera_at(position)
    scene.render.filepath = str(REVIEW / (name + '.png'))
    bpy.ops.render.render(write_still=True)
    print('RENDER', name, flush=True)
camera_data.ortho_scale = .48
camera_at((.08, -3, 1.62), (0, 0, 1.60))
scene.render.filepath = str(REVIEW / 'chef-face.png')
bpy.ops.render.render(write_still=True)
camera_data.ortho_scale = 2.12
camera_at((2.4, -5, 1.25))
for name, action, end in actions:
    if name not in ('Walk', 'Run', 'Search', 'Attack'):
        continue
    arm.animation_data.action = action
    scene.frame_set(max(1, end // 3))
    scene.render.filepath = str(REVIEW / ('chef-' + name.lower() + '.png'))
    bpy.ops.render.render(write_still=True)
    print('RENDER', name, flush=True)
print('CHEF BUILD COMPLETE', json.dumps(summary), flush=True)
