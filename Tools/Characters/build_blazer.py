"""Build the reference-guided blazer character with a local CC0 anatomical base. Run with Blender 4.5 --background --python this_file -- --source DIR --project DIR.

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
    parser.add_argument('--quick', action='store_true')
    return parser.parse_args(sys.argv[sys.argv.index('--') + 1:])


A = arguments()
SOURCE = Path(A.source)
PROJECT = Path(A.project)
OUT = PROJECT / 'ArtSource/Characters/Blazer'
UNITY = PROJECT / 'Assets/Game/Characters/Blazer'
REVIEW = PROJECT / 'Docs/Media/BlazerCharacterReview'
for directory in (OUT, UNITY / 'Models', REVIEW):
    directory.mkdir(parents=True, exist_ok=True)
REFERENCE = PROJECT / 'Docs/Media/CannibalReferences/blazer-turnaround.png'

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1
scene.render.fps = 30
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 16 if not A.quick else 5
scene.cycles.use_denoising = True
scene.render.resolution_x = 820
scene.render.resolution_y = 1080
scene.render.resolution_percentage = 100 if not A.quick else 72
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
# Match the narrower neutral stance of the supplied female turnaround.
for v in vertices:
    if v.z < 1.04:
        v.x *= .78 + .22 * max(0, min(1, (v.z - .85) / .19))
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


arm_data = bpy.data.armatures.new('Blazer anatomical skeleton')
arm = bpy.data.objects.new('BlazerCannibal', arm_data)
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
for i in range(5):
    bone = arm_data.edit_bones.new('hair.' + str(i))
    bone.head = ((i-2)*.048, .09, 1.50)
    bone.tail = ((i-2)*.048, .13, 1.13)
    bone.parent = arm_data.edit_bones['head']
bone = arm_data.edit_bones.new('badge')
bone.head = (0,-.175,1.15); bone.tail = (0,-.19,1.07)
bone.parent = arm_data.edit_bones['spine02']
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
image.name = 'Owner original blazer appearance sheet'
image.pack()
models = []


def material(name, color, roughness=.75, metallic=0, reference=False):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Roughness'].default_value = roughness
    shader.inputs['Metallic'].default_value = metallic
    if reference:
        tex = mat.node_tree.nodes.new('ShaderNodeTexImage')
        tex.image = image
        tex.extension = 'EXTEND'
        mat.node_tree.links.new(tex.outputs['Color'], shader.inputs['Base Color'])
    return mat


skin = material('Blazer reference skin', (.40,.26,.22), .64, reference=True)
cloth = material('Blazer reference cloth', (.065,.045,.06), .86, reference=True)
hair_mat = material('Blazer reference hair', (.035,.012,.009), .84, reference=True)
# A strand-scale bump breaks up the smooth scalp highlight.
shader=hair_mat.node_tree.nodes.get('Principled BSDF')
shader.inputs['Specular IOR Level'].default_value=.16
noise=hair_mat.node_tree.nodes.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value=240
bump=hair_mat.node_tree.nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value=.3; bump.inputs['Distance'].default_value=.001
hair_mat.node_tree.links.new(noise.outputs['Fac'],bump.inputs['Height'])
hair_mat.node_tree.links.new(bump.outputs['Normal'],shader.inputs['Normal'])
badge_mat = material('Blazer reference ID', (.65,.65,.6), .4, reference=True)
white = material('Aged blouse backing', (.47,.43,.40), .85)
red = material('Dark red neck fabric', (.15,.006,.013), .85)
black = material('Black leather', (.012,.009,.013), .32)
sole_mat = material('Worn shoe sole', (.008,.006,.008), .82)
metal = material('Dark silver fastenings', (.15,.14,.14), .36, .5)
eyes = material('Sclera', (.32,.27,.24), .25)
iris = material('Dark brown iris', (.025,.011,.006), .25)
pupil = material('Pupil and mouth cavity', (.002,.0002,.0003), .55)
teeth = material('Aged teeth', (.50,.44,.34), .38)


def uv_for(p, normal, tag, view='front'):
    x,y,z = p
    # The front subject is centred at x=240, the rear at x=982, and the
    # profile at x=578. All coordinates are measured on the supplied sheet.
    sy = 1013 - z * 580
    if tag == 'head':
        sy = 106 - (z - 1.5881) * 650
        sx = 244 + x * 685
        if z < 1.49:
            sy = 174 + (1.49-z)*570
            sx = 240 + x*580
        if view == 'side':
            sx = 555 + (y+.15)*440
    elif tag == 'hair':
        sx = (982-x*580) if view == 'back' else (244+x*580)
    elif tag == 'legs':
        sy = 1010-z*565
        sx = 240+x*580
        if view == 'back': sx = 982-x*580
    elif tag == 'id':
        sx = 240 + x * 690
        sy = 388 - (z-1.083)*650
    else:
        sx = 240+x*580
        if view == 'back': sx = 982-x*580
        if view == 'side': sx = 578+(y+.01)*580
    return (max(.001,min(.999,sx/1536)), max(.001,min(.999,1-sy/1024)))


def mesh_obj(name, verts, polys, mat, weights, tag='cloth', view=None):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], polys); mesh.update()
    obj = bpy.data.objects.new(name, mesh); scene.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.parent = arm
    obj['projection_region'] = tag
    obj['projection_view'] = view or 'automatic'
    groups = {}
    for i, values in enumerate(weights):
        total=sum(values.values()) or 1
        for bn,w in values.items():
            if bn not in arm_data.bones or w <= 0: continue
            if bn not in groups: groups[bn]=obj.vertex_groups.new(name=bn)
            groups[bn].add([i], w/total, 'REPLACE')
    modifier=obj.modifiers.new('Anatomical skinning','ARMATURE'); modifier.object=arm
    modifier.use_deform_preserve_volume=True
    uv=mesh.uv_layers.new(name='Appearance projection')
    for poly in mesh.polygons:
        poly.use_smooth=True
        for li in poly.loop_indices:
            co=mesh.vertices[mesh.loops[li].vertex_index].co
            facing=view or ('back' if poly.normal.y>.25 else 'front')
            uv.data[li].uv=uv_for(co,poly.normal,tag,facing)
    models.append(obj)
    return obj


def sums(items):
    result={}
    for item in items:
        for key,value in item.items(): result[key]=result.get(key,0)+value
    return result


normals=[Vector() for _ in vertices]
for f in faces:
    n=(vertices[f[1]]-vertices[f[0]]).cross(vertices[f[2]]-vertices[f[0]]).normalized()
    for i in f: normals[i]+=n


def part(name, selection, mat, offset=0, tag='cloth'):
    ids=sorted({i for f in selection for i in f}); remap={i:j for j,i in enumerate(ids)}
    pts=[]
    for i in ids:
        v=vertices[i].copy()+normals[i].normalized()*offset
        if tag=='cloth' and 1.10<v.z<1.36 and abs(v.x)<.17 and v.y<-.17:
            v.y=-.17-.0015*math.sin(v.z*120)
        pts.append(v)
    obj=mesh_obj(name,pts,[[remap[i] for i in f] for f in selection],mat,[vertex_weights[i] for i in ids],tag)
    return obj


head_faces=[]; arm_faces=[]; leg_faces=[]; coat_faces=[]
for f in faces:
    c=sum((vertices[i] for i in f),Vector())/len(f)
    weights=sums(vertex_weights[i] for i in f)
    hands=sum(w for k,w in weights.items() if k.startswith(('finger','metacarpal','wrist')))
    arms=sum(w for k,w in weights.items() if k.startswith(('upperarm','lowerarm')))
    if c.z>1.44 and arms<.5: head_faces.append(f)
    elif hands>.5 or (arms>1 and abs(c.x)>.385): arm_faces.append(f)
    elif c.z<.92 and arms<.6:
        if c.z>.068: leg_faces.append(f)
    else: coat_faces.append(f)
body=part('Face neck and ears',head_faces,skin,tag='head')
hands=part('Exposed forearms and articulated fingers',arm_faces,skin,tag='skin')
legs=part('Exposed legs and feet',leg_faces,skin,tag='legs')
jacket=part('Fitted blazer and cropped sleeves',coat_faces,cloth,.013)


def weighted_primitive(obj,mat,bone,tag='cloth',view=None):
    bpy.context.view_layer.objects.active=obj
    obj.select_set(True)
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    points=[v.co.copy() for v in obj.data.vertices]; polygons=[tuple(p.vertices) for p in obj.data.polygons]
    name=obj.name
    bpy.data.objects.remove(obj,do_unlink=True)
    return mesh_obj(name,points,polygons,mat,[{bone:1} for _ in points],tag,view)


def ellipsoid(name,center,size,mat,bone,tag='cloth',segments=24,rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings,location=center)
    obj=bpy.context.object; obj.name=name; obj.scale=size
    return weighted_primitive(obj,mat,bone,tag)


def tube(name,points,radius,mat,bone,tag='cloth',view=None):
    curve=bpy.data.curves.new(name,'CURVE'); curve.dimensions='3D'
    curve.bevel_depth=radius; curve.bevel_resolution=1; curve.resolution_u=2
    spline=curve.splines.new('POLY'); spline.points.add(len(points)-1)
    for p,xyz in zip(spline.points,points): p.co=(*xyz,1)
    obj=bpy.data.objects.new(name,curve); scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.select_all(action='DESELECT'); obj.select_set(True)
    bpy.ops.object.convert(target='MESH')
    return weighted_primitive(bpy.context.object,mat,bone,tag,view)


def solid_panel(name,pts,polys,mat,weights,tag='cloth',view=None,thickness=.0015):
    obj=mesh_obj(name,pts,polys,mat,weights,tag,view)
    modifier=obj.modifiers.new('Fabric thickness','SOLIDIFY'); modifier.thickness=thickness
    return obj


# Fitted pencil skirt: shaped waist/hips, knee-length hem, asymmetric tears and slit.
skirt_points=[]; skirt_polys=[]; skirt_weights=[]
for j in range(21):
    t=j/20; z=1.015-.405*t
    rx=.133+.025*math.sin(t*math.pi)-.004*t
    ry=.103+.024*math.sin(t*math.pi)
    for i in range(80):
        a=i/80*math.tau
        hem=(.008*math.sin(11*a)+.004*math.sin(19*a+1.3))*t**9
        skirt_points.append((rx*math.cos(a),-.009+ry*math.sin(a),z+hem))
        lower=.35*t
        sign='L' if math.cos(a)>0 else 'R'
        skirt_weights.append({'root':1-lower,'apron.'+sign:lower})
for j in range(20):
    for i in range(80):
        # A short hem slit follows the torn reference silhouette.
        if j>16 and i==57: continue
        a=j*80+i; b=j*80+(i+1)%80
        skirt_polys.append((a,a+80,b+80,b))
skirt=solid_panel('Tailored torn pencil skirt',skirt_points,skirt_polys,cloth,skirt_weights,thickness=.003)

# Real folded lapels sit just above the reference-textured jacket surface.
for sign in (-1,1):
    pts=[(sign*.020,-.121,1.445),(sign*.075,-.162,1.405),
         (sign*.113,-.179,1.352),(sign*.070,-.184,1.287),
         (sign*.056,-.181,1.337),(sign*.036,-.161,1.405)]
    solid_panel('Notched blazer lapel '+str(sign),pts,[(0,1,2,3,4,5)],cloth,[{'spine05':.7,'spine02':.3}]*6)
    collar=[(sign*.013,-.077,1.470),(sign*.052,-.093,1.452),
            (sign*.059,-.150,1.410),(sign*.025,-.137,1.428)]
    solid_panel('Folded white blouse collar '+str(sign),collar,[(0,1,2,3)],cloth,[{'neck01':.35,'spine05':.65}]*4)
    # Lower pocket flaps follow the same projection as the coat, avoiding duplicate painted details.
    pts=[(sign*.088,-.144,1.065),(sign*.143,-.128,1.073),
         (sign*.143,-.130,1.049),(sign*.091,-.148,1.042)]
    solid_panel('Blazer hip pocket flap '+str(sign),pts,[(0,1,2,3)],cloth,[{'spine02':.4,'root':.6}]*4)

scarf=[(-.034,-.133,1.431),(.034,-.133,1.431),(.021,-.165,1.366),(0,-.172,1.347),(-.023,-.160,1.373)]
solid_panel('Folded red neck insert',scarf,[(0,1,2,3,4)],red,[{'spine05':1}]*5)

# Lanyard ribbons use the matching strip of the owner's sheet, and remain independent 3D cloth.
for sign in (-1,1):
    pts=[]
    for j in range(17):
        t=j/16; x=sign*(.043*(1-t)+.004*t); z=1.425-.295*t
        y=-.130-.055*math.sin(t*math.pi*.6)
        pts.extend([(x-.0045,y-.003,z),(x+.0045,y-.003,z)])
    polys=[(j*2,j*2+1,j*2+3,j*2+2) for j in range(16)]
    solid_panel('Staff lanyard ribbon '+str(sign),pts,polys,cloth,[{'spine05':.4,'spine02':.6}]*len(pts),thickness=.001)
badge_pts=[(-.028,-.189,1.127),(.028,-.189,1.127),(.028,-.192,1.043),(-.028,-.192,1.043)]
badge=solid_panel('Staff ID printed card',badge_pts,[(0,1,2,3)],badge_mat,[{'badge':1}]*4,'id',thickness=.003)
tube('ID holder frame',[badge_pts[i] for i in (0,1,2,3,0)],.0016,black,'badge')
ellipsoid('ID metal attachment',(0,-.184,1.132),(.004,.002,.006),metal,'badge')

# Real pumps: shaped forefoot/vamp, a counter around the heel, thin sole and tapering heel.
for side in ('L','R'):
    foot=arm_data.bones['foot.'+side].head_local.copy()
    cx=foot.x
    # Cross sections run from toe tip to heel. The upper is open over the ankle.
    profile=[(-.154,.017,.022),(-.142,.037,.037),(-.112,.045,.048),
             (-.073,.043,.062),(-.035,.034,.084),(.005,.027,.092),(.035,.021,.083)]
    pts=[]
    for dy,width,top in profile:
        for k in range(16):
            a=k/15*math.pi
            pts.append((cx+width*math.cos(a),foot.y+dy,(.019+max(0,min(1,(dy+.09)/.125))*.040)+(top-(.019+max(0,min(1,(dy+.09)/.125))*.040))*math.sin(a)))
    polys=[]
    for j in range(len(profile)-1):
        for i in range(15):
            # Leave a real opening around the instep while retaining the side walls.
            if j>=3 and 4<=i<=10: continue
            a=j*16+i; polys.append((a,a+1,a+17,a+16))
    pump=solid_panel('Black leather pump upper '+side,pts,polys,black,[{'foot.'+side:1}]*len(pts),thickness=.0025)
    # The sole and heel are built as meshes, not floating ellipsoids.
    pts=[]
    for h in (.012,.021):
        for dy,width,top in profile:
            lift=max(0,min(1,(dy+.09)/.125))*.040
            pts.extend([(cx-width,foot.y+dy,h+lift),(cx+width,foot.y+dy,h+lift)])
    n=len(profile)*2; polys=[]
    for j in range(len(profile)-1):
        a=j*2; polys.extend([(a,a+1,a+3,a+2),(a+n,a+2+n,a+3+n,a+1+n)])
    for j in range(n-1): polys.append((j,j+1,j+1+n,j+n))
    mesh_obj('Thin pump sole '+side,pts,polys,sole_mat,[{'foot.'+side:1}]*len(pts))
    heelpts=[]
    for z,rx,ry in ((.002,.010,.009),(.030,.012,.014),(.058,.017,.022)):
        for i in range(8):
            a=i/8*math.tau; heelpts.append((cx+rx*math.cos(a),foot.y+.013+ry*math.sin(a),z))
    hf=[]
    for j in range(2):
        for i in range(8): hf.append((j*8+i,j*8+(i+1)%8,(j+1)*8+(i+1)%8,(j+1)*8+i))
    hf.extend([tuple(reversed(range(8))),tuple(range(16,24))])
    mesh_obj('Tapered pump heel '+side,heelpts,hf,black,[{'foot.'+side:1}]*len(heelpts))
    # Tiny studs visible through the hair.
    ear=Vector((.072 if side=='L' else -.072,-.015,1.556))
    ellipsoid('Ear stud '+side,ear,(.0028,.0028,.0028),metal,'head')
    center=arm_data.bones['eye.'+side].head_local.copy()
    ellipsoid('Eyeball '+side,center,(.0117,.012,.0117),eyes,'eye.'+side)
    ellipsoid('Brown iris '+side,center+Vector((0,-.0119,0)),(.0044,.001,.0044),iris,'eye.'+side,segments=20)
    ellipsoid('Pupil '+side,center+Vector((0,-.0127,0)),(.0022,.0004,.0022),pupil,'eye.'+side,segments=16)

# Layered, tapered hair geometry replaces the previous cylindrical locks.
hairpts=[]; hairpolys=[]
for j in range(19):
    t=j/18
    for i in range(97):
        phi=i/96*math.tau
        back=(math.sin(phi)+1)/2
        limit=1.22+1.25*back
        theta=.012+t*limit
        hairpts.append((.088*math.sin(theta)*math.cos(phi),
                        -.047+.121*math.sin(theta)*math.sin(phi),
                        1.607+.111*math.cos(theta)))
for j in range(18):
    for i in range(96):
        a=j*97+i; hairpolys.append((a,a+97,a+98,a+1))
solid_panel('Centre parted scalp hair',hairpts,hairpolys,hair_mat,[{'head':1}]*len(hairpts),'hair',thickness=.001)

def hair_lock(name,path,widths,view,bone,weight_bone=None):
    pts=[]; polys=[]; weights=[]; cols=8
    for j,(center,width) in enumerate(zip(path,widths)):
        t=j/(len(path)-1)
        for i in range(cols+1):
            u=i/cols*2-1
            # Broad convex cross section with small strand ridges; ends taper to a point.
            pts.append((center[0]+width*u,center[1]-.005*(1-u*u)+.0012*math.sin(i*math.pi),center[2]+.003*math.cos(u*math.pi)))
            blend=max(0,t-.15)*.75 if weight_bone else 0
            weights.append({bone:1-blend,weight_bone:blend} if weight_bone else {bone:1})
    for j in range(len(path)-1):
        for i in range(cols):
            a=j*(cols+1)+i; polys.append((a,a+1,a+cols+2,a+cols+1))
    if view=='front': polys=[tuple(reversed(f)) for f in polys]
    return solid_panel(name,pts,polys,hair_mat,weights,'hair',view,.001)

for strand in range(15):
    u=(strand-7)/7; path=[]; widths=[]
    end=1.125+.045*math.sin(strand*1.9)
    for j in range(22):
        t=j/21
        path.append((u*(.064+.065*math.sin(t*math.pi*.7))+.006*math.sin(t*11+strand),
                     .047+.105*math.sin(t*math.pi*.55),1.68+(end-1.68)*t))
        widths.append((.012+.009*math.sin(t*math.pi))*(1-t**9)+.0006)
    hair_lock('Back hair layer '+str(strand),path,widths,'back','head','hair.'+str(min(4,int((strand/15)*5))))
for sign in (-1,1):
    for strand in range(5):
        path=[]; widths=[]
        for j in range(22):
            t=j/21
            x=sign*(.020+(.067+strand*.008)*math.sin(t*math.pi*.6))
            y=-.085-.074*math.sin(t*math.pi*.8)
            z=1.704-(.33+.035*strand)*t
            path.append((x,y,z)); widths.append((.011+.007*math.sin(t*math.pi))*(1-t**7)+.0006)
        hair_lock('Face framing brown hair '+str(sign)+' '+str(strand),path,widths,'front','head')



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
        rotate('upperarm01.' + side, x=swing * (34 if running else 15) - (8 if running else 0), y=sign * 33)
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


# Project the lowered-arm reference pose into the UVs while retaining a neutral
# editable rest skeleton. Mesh positions and navigation translation stay separate.
reset_pose(); pose_arms(0); bpy.context.view_layer.update()
depsgraph=bpy.context.evaluated_depsgraph_get()
for obj in models:
    evaluated=obj.evaluated_get(depsgraph); temp=evaluated.to_mesh()
    tag=obj['projection_region']; fixed=obj['projection_view']
    for poly in obj.data.polygons:
        n=temp.polygons[poly.index].normal
        facing=fixed if fixed!='automatic' else ('back' if n.y>.35 else 'front')
        for li in poly.loop_indices:
            index=obj.data.loops[li].vertex_index
            obj.data.uv_layers.active.data[li].uv=uv_for(temp.vertices[index].co,n,tag,facing)
    evaluated.to_mesh_clear()
reset_pose(); bpy.context.view_layer.update()

# Keep separately editable costume pieces in the source file; export a joined copy.
editable=bpy.data.collections.new('Editable source parts - unhide for art changes')
scene.collection.children.link(editable)
copies=[]
for obj in models:
    duplicate=obj.copy(); duplicate.data=obj.data.copy(); scene.collection.objects.link(duplicate)
    copies.append(duplicate)
    for col in list(obj.users_collection): col.objects.unlink(obj)
    editable.objects.link(obj)
editable.hide_render=True; editable.hide_viewport=True
for obj in copies:
    bpy.ops.object.select_all(action='DESELECT'); obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    for mod in list(obj.modifiers):
        if mod.type=='SOLIDIFY': bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.ops.object.select_all(action='DESELECT')
for obj in copies: obj.select_set(True)
bpy.context.view_layer.objects.active=copies[0]
bpy.ops.object.join(); combined=bpy.context.object
combined.name='Blazer body costume hair and accessories'
models=[combined]

actions=[]
for name,seconds in (('Idle',3.0),('Walk',.80),('Run',.58),('Search',3.0),('Attack',1.1)):
    action=bpy.data.actions.new('Blazer_'+name); action.use_fake_user=True
    arm.animation_data_create(); arm.animation_data.action=action
    count=round(seconds*30)
    for frame in range(count+1):
        t=frame/count; reset_pose()
        if name in ('Walk','Run'):
            locomotion(t,name=='Run')
            for side in ('L','R','C'):
                pb=arm.pose.bones['apron.'+side]
                pb.rotation_quaternion=Quaternion().slerp(pb.rotation_quaternion,.42)
        else:
            pose_arms(0)
            rotate('spine02',x=math.sin(t*math.tau)*.45)
            if name=='Search':
                rotate('head',z=math.sin(t*math.tau)*25,x=-2)
                rotate('neck01',z=math.sin(t*math.tau-.3)*6)
            elif name=='Attack':
                reach=math.sin(math.pi*t)**2
                for side,sign in (('L',1),('R',-1)):
                    rotate('upperarm01.'+side,x=-75*reach,y=sign*(33-20*reach))
                    rotate('lowerarm01.'+side,x=-16+11*reach)
                rotate('spine05',x=12*reach); rotate('head',x=-7*reach)
        facial(t,name)
        for i in range(5):
            rotate('hair.'+str(i),x=math.sin(t*math.tau+i*.25)*(1.5 if name in ('Walk','Run') else .35))
        rotate('badge',x=math.sin(t*math.tau-.5)*(4 if name=='Run' else 1))
        for pb in arm.pose.bones:
            pb.keyframe_insert('rotation_quaternion',frame=frame+1,group=pb.name)
            if pb.name=='root' or pb.location.length>.00001 or pb.name.startswith(('oculi','orbicularis')):
                pb.keyframe_insert('location',frame=frame+1,group=pb.name)
    actions.append((name,action,count+1))
    print('ACTION',name,count+1,flush=True)
arm.animation_data.action=actions[0][1]
scene.frame_start=1; scene.frame_end=91; scene.frame_set(1)

# Neutral photographic studio for inspecting actual 3D geometry from every side.
studio=bpy.data.collections.new('Review studio - not exported'); scene.collection.children.link(studio)
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.035,.043,.055,1)
scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.4
def studio_link(obj):
    for col in list(obj.users_collection): col.objects.unlink(obj)
    studio.objects.link(obj)
    return obj
for name,location,energy,size,color in (
    ('Large warm key',(-2,-3.8,3.4),280,3,(1,.92,.86)),
    ('Soft fill',(2.5,-2,2),140,3,(.80,.88,1)),
    ('Hair rim',(0,2,2.6),320,2,(1,.90,.82))):
    data=bpy.data.lights.new(name,'AREA'); data.energy=energy; data.shape='DISK'; data.size=size; data.color=color
    obj=bpy.data.objects.new(name,data); studio.objects.link(obj); obj.location=location
    obj.rotation_euler=(Vector((0,0,1))-obj.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.mesh.primitive_cylinder_add(vertices=96,radius=.63,depth=.025,location=(0,0,-.020))
plinth=studio_link(bpy.context.object); plinth.name='Neutral character inspection base'
plinth.data.materials.append(material('Studio charcoal',(.030,.038,.048),.94))
camera_data=bpy.data.cameras.new('Blazer review camera'); camera=bpy.data.objects.new('Blazer review camera',camera_data)
studio.objects.link(camera); scene.camera=camera; camera_data.type='ORTHO'; camera_data.ortho_scale=1.96
def camera_at(location,target=(0,0,.87)):
    camera.location=location; camera.rotation_euler=(Vector(target)-camera.location).to_track_quat('-Z','Y').to_euler()
camera_at((2,-5,1.30))
arm['draft_status']='Reference-guided reconstruction; likeness requires visual review.'
arm['source']='Owner blazer-turnaround.png; CC0 MakeHuman anatomy, skeleton and weights.'
arm['root_motion']='In place. Navigation controls translation.'
arm['editable_geometry']='Separate source meshes retained in the hidden editable source collection.'
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); combined.select_set(True)
bpy.context.view_layer.objects.active=arm
bpy.ops.export_scene.fbx(filepath=str(UNITY/'Models/BlazerCannibal.fbx'),use_selection=True,
    object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,
    bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,
    path_mode='COPY',embed_textures=True,use_mesh_modifiers=True)
bpy.ops.export_scene.gltf(filepath=str(OUT/'BlazerCannibal.glb'),export_format='GLB',use_selection=True,
    export_animations=True,export_animation_mode='ACTIONS',export_yup=True)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'BlazerCannibal.blend'))
summary={'status':'reference reconstruction for visual review','character':'blazer woman',
         'bones':len(arm_data.bones),'mesh_objects':1,'editable_parts':len(copies),
         'vertices':len(combined.data.vertices),'polygons':len(combined.data.polygons),
         'actions':[{'name':name,'frames':end,'fps':30} for name,action,end in actions],
         'source_appearance':str(REFERENCE.relative_to(PROJECT)),'exact_likeness':'not established',
         'unity_integration':'FBX exported; separate preview, campaign assignment pending art review'}
(OUT/'build-manifest.json').write_text(json.dumps(summary,indent=2))
views=[('front',(0,-5,1.08)),('three-quarter',(2.2,-5,1.20)),('side',(5,0,1.08)),('rear',(0,5,1.08))]
for name,position in views:
    camera_at(position); scene.render.filepath=str(REVIEW/('blazer-'+name+'.png'))
    bpy.ops.render.render(write_still=True); print('RENDER',name,flush=True)
camera_data.ortho_scale=.38; camera_at((.02,-3,1.595),(0,-.02,1.595))
scene.render.filepath=str(REVIEW/'blazer-face.png'); bpy.ops.render.render(write_still=True)
if not A.quick:
    camera_data.ortho_scale=1.96; camera_at((2.2,-5,1.20))
    for name,action,end in actions:
        if name=='Idle': continue
        arm.animation_data.action=action; scene.frame_set(max(1,end//3))
        scene.render.filepath=str(REVIEW/('blazer-'+name.lower()+'.png'))
        bpy.ops.render.render(write_still=True); print('RENDER',name,flush=True)
print('BLAZER BUILD COMPLETE',json.dumps(summary),flush=True)


