"""Preview the decoded BMV1/BMA1. No source geometry is used in the shots."""
import sys
import bpy
import numpy as np
from math import radians, pi
from mathutils import Vector
from model import ROOT,PIVOTS
from verify import load

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine='CYCLES'
sc.cycles.samples=6 if '--draft' in sys.argv else 24
sc.cycles.use_denoising=True
sc.cycles.max_bounces=4
sc.render.resolution_percentage=50 if '--draft' in sys.argv else 100
sc.render.image_settings.color_mode='RGB'
sc.world=bpy.data.worlds.new('Studio')
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
sc.render.use_stamp=False
out=ROOT/('_tmp' if '--draft' in sys.argv else 'docs/preview')
out.mkdir(exist_ok=True,parents=True)


def material(name,color,rough=.7,texture=0):
    m=bpy.data.materials.new(name)
    nt=m.node_tree
    bs=nt.nodes['Principled BSDF']
    bs.inputs['Base Color'].default_value=(*color,1)
    bs.inputs['Roughness'].default_value=rough
    if texture:
        noise=nt.nodes.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value=texture
        noise.inputs['Detail'].default_value=6
        nt.links.new(nt.nodes.new('ShaderNodeTexCoord').outputs['Object'],noise.inputs['Vector'])
        ramp=nt.nodes.new('ShaderNodeValToRGB')
        for e,p,f in zip(ramp.color_ramp.elements,[.31,.69],[.35,1.3]):
            e.position=p
            e.color=(*[c*f for c in color],1)
        nt.links.new(noise.outputs[0],ramp.inputs[0])
        nt.links.new(ramp.outputs[0],bs.inputs['Base Color'])
        bump=nt.nodes.new('ShaderNodeBump')
        bump.inputs['Distance'].default_value=.007
        nt.links.new(noise.outputs[0],bump.inputs['Height'])
        nt.links.new(bump.outputs['Normal'],bs.inputs['Normal'])
    return m


rgb,meshes=load()
im=bpy.data.images.new('safe',1024,1024,alpha=False)
pixels=np.ones((1024,1024,4),dtype='f')
pixels[:,:,:3]=rgb/255
im.pixels.foreach_set(pixels.ravel())
im.update()
safe=material('Safe',(.1,.1,.1),.64)
nt=safe.node_tree
map_node=nt.nodes.new('ShaderNodeTexImage')
map_node.image=im
nt.links.new(map_node.outputs[0],nt.nodes['Principled BSDF'].inputs['Base Color'])
models={}
for name,(v,uv,f) in meshes.items():
    me=bpy.data.meshes.new(name)
    me.from_pydata(v.tolist(),[],f.tolist())
    me.materials.append(safe)
    me.uv_layers.new().data.foreach_set('uv',uv[f.ravel()].ravel().tolist())
    me.update()
    models[name]=me


def obj(name,data,p):
    o=bpy.data.objects.new(name,data)
    sc.collection.objects.link(o)
    o.location=p
    return o


def stage(opened=False):
    for o in list(sc.objects): bpy.data.objects.remove(o,do_unlink=True)
    sc.world.color=(.082,.10,.135)
    rig={}
    for k,p in PIVOTS.items():
        parent='Door' if k in ('Dial','Handle') else 'Body' if k!='Body' else None
        rig[k]=obj(k,models[k],Vector(p)-Vector(PIVOTS.get(parent,(0,0,0))))
        rig[k].parent=rig.get(parent)
    if opened:
        rig['Door'].rotation_euler.z=radians(105)
        rig['Handle'].rotation_euler.y=pi/2


def aim(o,target):
    o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()


def light(p,w,col,size,target,angle=0):
    d=bpy.data.lights.new('Light','SPOT' if angle else 'AREA')
    d.energy=w
    d.color=col
    if angle:
        d.spot_size=radians(angle)
        d.spot_blend=.81
        d.shadow_soft_size=size
    else: d.size=size
    aim(obj('Light',d,p),target)


def render(name,p,target,lens,w,h,ortho=0):
    cam=bpy.data.cameras.new(name)
    sc.camera=obj(name,cam,p)
    aim(sc.camera,target)
    cam.lens=lens
    cam.clip_start=.015
    if ortho:
        cam.type='ORTHO'
        cam.ortho_scale=ortho
    sc.render.resolution_x=w
    sc.render.resolution_y=h
    sc.render.filepath=str(out/(name+'.png'))
    bpy.ops.render.render(write_still=True)


def cube(p,d,m,b=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    o=bpy.context.object
    for v in o.data.vertices:
        v.co=Vector([a*s for a,s in zip(v.co,d)])
    o.data.materials.append(m)
    if b:
        bevel=o.modifiers.new('Corner','BEVEL')
        bevel.width=b
    return o


def studio():
    floor=material('Slate',(.061,.074,.09),.85,3)
    cube((0,0,-.04),(140,140,.08),floor)
    light((1.68,1.56,2.52),180,(1,.79,.55),1.25,(0,0,.54))
    light((-1.5,1.3,1.6),90,(.65,.78,1),1.7,(0,0,.6))
    light((-.4,-1.7,1.99),117,(.65,.86,1),1.7,(0,0,.74))


def silhouette():
    # Orthographic profile, 1.80 m from boot sole to crown.
    pts=[(-.15,0),(-.17,.025),(-.16,.051),(-.064,.095),(-.075,.157),
         (-.074,.34),(-.081,.49),(-.105,.535),(-.085,.76),(-.104,.87),
         (-.102,.98),(-.116,1.06),(-.11,1.17),(-.14,1.31),(-.119,1.41),
         (-.073,1.475),(-.067,1.531),(-.128,1.542),(-.145,1.56),(-.142,1.594),
         (-.161,1.613),(-.141,1.65),(-.145,1.676),(-.133,1.74),(-.09,1.783),
         (-.032,1.80),(.028,1.792),(.07,1.753),(.08,1.68),(.07,1.622),
         (.044,1.566),(.053,1.51),(.135,1.444),(.164,1.30),(.139,1.09),
         (.146,.976),(.151,.88),(.108,.696),(.082,.532),(.11,.345),
         (.083,.214),(.08,.123),(.098,.045),(.094,0),(.025,0),(.02,.012),(-.047,0)]
    # Show the far boot and the bent arm in profile.
    ink=material('Silhouette',(.003,.004,.006))
    ink.node_tree.nodes['Principled BSDF'].inputs['Specular IOR Level'].default_value=0
    arm=[(-.058,1.405),(.072,1.39),(.039,1.14),(-.066,.925),(-.08,.82),
         (-.12,.793),(-.152,.811),(-.159,.879),(-.14,.91),(-.165,.88),
         (-.175,.913),(-.149,.957),(-.074,1.15)]
    leg=[(-.027,.894),(.114,.889),(.065,.561),(-.016,.366),(-.089,.1),
         (-.104,.018),(-.182,.008),(-.197,0),(-.302,0),(-.308,.034),
         (-.286,.062),(-.189,.109),(-.154,.26),(-.155,.374),(-.118,.515)]
    for outline in [arm,leg]:
        detail=bpy.data.meshes.new('Outline')
        detail.from_pydata([(.012,y,z) for y,z in outline],[],[list(range(len(outline)))])
        detail.materials.append(ink)
        obj('Profile',detail,(0,1.01,0))
    me=bpy.data.meshes.new('Scale')
    me.from_pydata([(0,y,z) for y,z in pts],[],[list(range(len(pts)))])
    me.materials.append(ink)
    obj('1.80 m',me,(0,1.01,0))
    rule=ink
    cube((.02,1.34,.9),(.006,.006,1.8),rule)
    for i in range(19):
        cube((.02,1.34,.10*i),(.008,.064 if i%5==0 or i==18 else .026,.005),rule)
    label=bpy.data.curves.new('Height','FONT')
    label.body='1.80 m'
    label.size=.075
    label.align_x='CENTER'
    label.materials.append(rule)
    obj('Height',label,(.02,1.29,1.845)).rotation_euler=(pi/2,0,pi/2)


def corridor():
    sc.world.color=(.003,.005,.009)
    brick=material('Stone',(.16,.155,.14),.88,7)
    wall=material('Plaster',(.19,.178,.14),.9,3)
    trim=material('Wainscot',(.048,.067,.067),.76,16)
    pipe=material('Pipe',(.14,.059,.038),.56,9)
    for x in range(-4,5):
        for y in range(-1,7):
            cube((x*.50,y*.5,-.047),(.498,.498,.094),brick,.003)
    cube((0,-.57,1.8),(6,.18,3.8),wall)
    cube((0,-.46,.425),(6,.07,.85),trim)
    for z in (.07,.86):
        cube((0,-.425,z),(6,.082,.062),trim,.009)
    for x in (-1.35,-1.10,-.94,.76,.93,1.42):
        r=.064 if x in (-1.1,.76) else .042
        for z,h,mult in [(1.52,3.04,1),(.28,.067,1.24),(1.24,.09,1.32),(1.35,.033,1.15)]:
            bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=r*mult,depth=h,location=(x,-.30,z))
            bpy.context.object.data.materials.append(pipe)
    cube((-1.64,1.9,1.4),(.2,5,3),wall)
    light((1.75,.77,2.19),29,(.26,.49,.79),1.05,(0,0,.84))
    light((-.94,.18,2.48),11,(.56,.81,.94),.84,(-.60,0,1))
    light((.38,1.99,1.28),172,(1,.78,.49),.056,(0,.38,.54),52)


def wanted(k):
    return '--only' not in sys.argv or k in sys.argv[sys.argv.index('--only')+1:]


if wanted('closed'):
    stage()
    studio()
    render('closed',(1.43,2.51,1.39),(0,.035,.525),67,1320,1320)
if wanted('open'):
    stage(True)
    studio()
    light((.32,1.5,.89),39,(1,.76,.57),.65,(0,-.1,.44))
    render('open',(1.37,2.98,1.46),(-.08,.27,.52),61,1536,1280)
if wanted('dial'):
    stage()
    studio()
    render('dial',(.01,1.45,.63),(.01,.45,.63),130,1440,1200)
if wanted('side'):
    stage()
    studio()
    board=material('Board',(.018,.021,.027))
    bs=board.node_tree.nodes['Principled BSDF']
    bs.inputs['Emission Color'].default_value=(.24,.28,.32,1)
    bs.inputs['Emission Strength'].default_value=1
    cube((-2.2,0,1.1),(.03,6,2.2),board)
    cube((0,0,-.52),(8,8,1.04),material('Baseline',(.032,.036,.048)))
    guide=board.copy()
    guide.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value=.67
    for i in range(1,19):
        cube((-2.16,.5,.1*i),(.008,2.22,.0025 if i%5==0 or i==18 else .0012),guide)
    silhouette()
    render('side',(4,.52,.935),(0,.52,.935),50,1280,1280,2.14)
if wanted('flashlight'):
    stage()
    corridor()
    render('flashlight',(.59,2.30,1.48),(0,.16,.53),39,1600,1080)
