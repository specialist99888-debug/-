"""Write editable passenger assets from the validated skin. No external
textures are needed at load time. Invoke via bpy 4.5 in an empty session.
"""
from pathlib import Path
import math
import sys
import bpy
import numpy as np
from mathutils import Vector

work=Path(sys.argv[1]).resolve()
dest=Path(sys.argv[2]).resolve()
dest.mkdir(parents=True,exist_ok=True)
data=np.load(work/'posed.npz')
scene=bpy.context.scene

def xyz(p):
    return np.asarray(p)[...,[0,2,1]]*[.01,-.01,.01]

def add(obj):
    scene.collection.objects.link(obj)
    return obj

def erase():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    global scene
    scene=bpy.context.scene

erase()
armature=bpy.data.armatures.new('Mira')
actor=add(bpy.data.objects.new('Quartermaster',armature))
bpy.context.view_layer.objects.active=actor
actor.select_set(True)
joints=[
 ('Hips',None,(0,0,0),(0,102.7,4.6)),
 ('Spine','Hips',(0,102.7,4.6),(0,145.547,27.066)),
 ('Head','Spine',(0,145.547,27.066),(0,174.8,29.3)),
 ('Ponytail','Head',(5.5,176.447,22.466),(10,154.6,16.3)),
 ('Write','Hips',(-6.4,103.65,64.14),(-22.1,110.85,57.5)),
 ('Palm','Hips',(17.6,104.51,55.3),(7.7,102.31,69.8))
]
bpy.ops.object.mode_set(mode='EDIT')
for name,parent,a,b in joints:
    bone=armature.edit_bones.new(name)
    bone.head=xyz(a);bone.tail=xyz(b)
    if parent:bone.parent=armature.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')

mesh=bpy.data.meshes.new("Pilot")
q=xyz(data['q'])
faces=data['faces']
mesh.from_pydata(q.tolist(),[],faces.tolist())
mesh.update()
mesh.normals_split_custom_set_from_vertices((xyz(data['n'])*100).tolist())
mesh.polygons.foreach_set('use_smooth',np.ones(len(faces),dtype=bool))
uv=mesh.uv_layers.new(name='Atlas')
uv.data.foreach_set("uv",np.ascontiguousarray(data['uv'][data['tri']].astype('f')).ravel())
material=bpy.data.materials.new(name='Flight Jacket')
material.use_nodes=True
nodes=material.node_tree.nodes
bsdf=nodes.get("Principled BSDF")
bsdf.inputs['Roughness'].default_value=.84
base=nodes.new("ShaderNodeTexImage")
base.image=bpy.data.images.load(str(work/'MiraCoat.jpg'))
base.image.pack()
base.location=(-340,300)
material.node_tree.links.new(base.outputs['Color'],bsdf.inputs['Base Color'])
mesh.materials.append(material)
coat=add(bpy.data.objects.new('Mira',mesh))

def bind(obj):
    obj.parent=actor
    m=obj.modifiers.new(name="Skin",type='ARMATURE')
    m.object=actor
bind(coat)
weights=data['skin']
groups=[coat.vertex_groups.new(name=j[0]) for j in joints]
for j,(a,b,v,_) in enumerate(weights):
    groups[a].add([j],int(v)/255,'REPLACE')
    if v!=255:groups[b].add([j],1-int(v)/255,'REPLACE')

pen=Vector(xyz(joints[4][2]))
direction=Vector((.65,.115,-1)).normalized()*-1
for i,(a,b,ra,rb,color) in enumerate(((0,.0048,.00032,.00147,'271c22'),(.0048,.021,.00147,.0044,'edbe82'),
     (.021,.148,.0044,.0044,'fa9618'),(.148,.163,.0046,.0046,'976537'),(.163,.174,.0043,.0041,'c6573b'))):
    bpy.ops.mesh.primitive_cone_add(vertices=6,radius1=ra,radius2=rb,depth=b-a,location=pen+direction*((a+b)/2))
    item=bpy.context.object;item.name='Pencil'+str(i)
    item.rotation_euler=direction.to_track_quat('Z','Y').to_euler()
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    mat=bpy.data.materials.new(name='Paint'+str(i))
    mat.diffuse_color=tuple((x/255)**2.2 for x in bytes.fromhex(color))+(1.,)
    item.data.materials.append(mat)
    bind(item)
    item.vertex_groups.new(name="Write").add(list(range(len(item.data.vertices))),1.,'REPLACE')

scene.render.fps=30
scene.frame_start=1;scene.frame_end=181
for f in range(1,182,2):
    k=(f-1)*math.pi/90.
    stroke=math.sin(26*k)
    wave=math.sin(2*k)
    blend=min(1.,max(0.,2*math.cos(k)+.3))
    for j in (1,2,3,4):
        pb=actor.pose.bones[joints[j][0]]
        pb.rotation_mode='XYZ'
        if j==1:pb.rotation_euler=(math.radians(.3*wave),0.,0.)
        if j==2:pb.rotation_euler=(math.radians(-18*(1-blend)+.56*wave),math.radians(7*(1-blend)),.027*wave)
        if j==3:pb.rotation_euler=(.027*wave,.023*math.cos(2*k),.032*math.sin(3*k))
        if j==4:
            shift=Vector((-.006*(1-blend)*math.sin(5*k),-.003*(1-blend)*stroke,.021*blend))
            pb.location=pb.bone.matrix_local.to_3x3().inverted()@shift
            pb.keyframe_insert(data_path="location",frame=f)
        pb.keyframe_insert(data_path="rotation_euler",frame=f)
actor.animation_data.action.name="Manifest"
scene.frame_set(1)
bpy.ops.object.select_all(action='SELECT')
glb=str(dest/'Mira-Dispatch.glb')
fbx=str(dest/'Mira-Dispatch.fbx')
bpy.ops.export_scene.gltf(filepath=glb,export_format="GLB",export_animations=True,
    export_skins=True,export_yup=True,export_image_format='AUTO',export_cameras=False)
bpy.ops.export_scene.fbx(filepath=fbx,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',
    use_mesh_modifiers=False,add_leaf_bones=False,embed_textures=True,path_mode="COPY",bake_anim=True,
    bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False)
for target in (glb,fbx):
    erase()
    if target==fbx:bpy.ops.import_scene.fbx(filepath=target)
    else:bpy.ops.import_scene.gltf(filepath=target)
    actors=[o for o in scene.objects if o.type=='ARMATURE']
    assert len(actors)==1 and len(actors[0].pose.bones)>=6
    objects=[o for o in scene.objects if o.type=='MESH']
    count=sum(len(o.data.polygons) for o in objects)
    assert 89755<count<90500
    assert len(bpy.data.actions)>0 and actors[0].animation_data is not None
    assert any(i.size[0]==4096 for i in bpy.data.images)
    print(Path(target).name,'OK',len(actors[0].pose.bones),'bones',count,'faces',len(bpy.data.actions),'actions')
