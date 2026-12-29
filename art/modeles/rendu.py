import bpy,sys,math
from mathutils import Vector
src,out,w,h,spp,names=sys.argv[sys.argv.index('--')+1:]
w,h,spp=int(w),int(h),int(spp)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
s=bpy.context.scene
obs=[o for o in s.objects if o.type=='MESH']
pts=[o.matrix_world@Vector(c) for o in obs for c in o.bound_box]
lo=Vector([min(p[i] for p in pts) for i in range(3)]);hi=Vector([max(p[i] for p in pts) for i in range(3)])
c=(lo+hi)/2;H=hi.z-lo.z
print('BOITE',lo,hi)
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=spp;s.cycles.use_denoising=True
s.render.threads_mode='FIXED';s.render.threads=3
s.view_settings.view_transform='Standard'
wd=bpy.data.worlds.new('w');s.world=wd;wd.use_nodes=True
bg=wd.node_tree.nodes['Background'];bg.inputs[0].default_value=(.62,.6,.68,1);bg.inputs[1].default_value=.75
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));s.collection.objects.link(cam);s.camera=cam;cam.data.type='ORTHO'
sun=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN'));s.collection.objects.link(sun);sun.data.energy=2.6;sun.data.angle=.2;sun.data.color=(1,.94,.84)
s.render.resolution_x=w;s.render.resolution_y=h
V={'face':(0,.5,1.12,8),'trois':(40,.5,1.12,8),'cote':(90,.5,1.12,8),'dos':(180,.5,1.12,8),'tete':(12,.80,.42,4),'jeu':(25,.5,1.12,50),'main':(0,.42,.35,8)}
for n in names.split(','):
    a,z,size,el=V[n];a=math.radians(a);e=math.radians(el)
    t=Vector((c.x,c.y,lo.z+H*z))
    d=Vector((math.cos(a)*math.cos(e),math.sin(a)*math.cos(e),math.sin(e)))
    if n=='main': t.y=hi.y-.12*H
    cam.location=t+d*4*H;cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=size*H
    l=Vector((math.cos(a+.7)*.8,math.sin(a+.7)*.8,1));sun.rotation_euler=(-l).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=f'{out}/{n}.png';bpy.ops.render.render(write_still=True)
