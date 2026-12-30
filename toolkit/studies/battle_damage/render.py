import sys; sys.path.insert(0,'/tmp/pk')
import bpy, numpy as np, math
from mathutils import Vector as V, Quaternion as Q
from PIL import Image
D='/tmp/trial/out/'; part,mode,out=sys.argv[1:4]; close=len(sys.argv)>4
def load(f):
    b=open(D+f+'.bin','rb').read(); n,t=np.frombuffer(b,'i4',2); p=8; v=np.frombuffer(b,'f4',n*3,p).reshape(-1,3); p+=n*12; no=np.frombuffer(b,'f4',n*3,p).reshape(-1,3); p+=n*12; uv=np.frombuffer(b,'f4',n*2,p).reshape(-1,2); p+=n*8; return v,no,uv,np.frombuffer(b,'i4',t,p).reshape(-1,3)
# Unity (x, y along, z) is left handed: swap y and z
sw=lambda a: a[:,[0,2,1]]*np.array((1,1,1))
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
def obj(name,v,no,uv,t,mat):
    m=bpy.data.meshes.new(name); m.from_pydata(sw(v).tolist(),[],t[:,::-1].tolist()); l=m.uv_layers.new(); idx=np.zeros(len(m.loops),'i4'); m.loops.foreach_get('vertex_index',idx); l.data.foreach_set('uv',uv[idx].astype('f4').ravel()); m.polygons.foreach_set('use_smooth',[True]*len(m.polygons)); m.normals_split_custom_set_from_vertices(sw(no).tolist()); m.materials.append(mat); o=bpy.data.objects.new(name,m); sc.collection.objects.link(o); return o
def mat(name,img,scale=1,alpha=False,rough=.55):
    m=bpy.data.materials.new(name); m.use_nodes=True; N=m.node_tree; b=N.nodes['Principled BSDF']; t=N.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(img); u=N.nodes.new('ShaderNodeUVMap'); k=N.nodes.new('ShaderNodeVectorMath'); k.operation='SCALE'; k.inputs['Scale'].default_value=scale; N.links.new(u.outputs[0],k.inputs[0]); N.links.new(k.outputs[0],t.inputs[0]); N.links.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough
    b.inputs['Specular IOR Level'].default_value=.05 if alpha else .3
    if alpha: N.links.new(t.outputs[1],b.inputs['Alpha'])
    return m
P='/home/user/kerbach-engineering/GameData/KerbachEngineering/Shapes/'
skin=mat('skin',D+'skin.png',.25); obj('skin',*load(part),skin)
hits=[list(map(float,l.split())) for l in open(D+part+'_hits.txt')]
if mode=='ours': obj('hits',*load(part+'_hits'),mat('hits',D+'atlas.png',1,True,.7))
elif mode=='today':
    m=mat('bda','/tmp/bh02.png',1,False,.9)
    for h in hits:
        at,n=V(h[:3]),V(h[3:6])
        for off in (.05,-.05):          # BDArmory puts one 5 cm to either side along the world's x
            q=V((0,0,1)).rotation_difference(n); ring=[(math.cos(i*math.pi/10),math.sin(i*math.pi/10)) for i in range(20)]; v=np.array([at+V((off,0,0))+q@V((c*.05,s*.05,0)) for c,s in ring]); obj('d',v,np.array([list(n)]*20),np.array([(c/2+.5,s/2+.5) for c,s in ring]),np.array([(0,i,i+1) for i in range(1,19)]),m)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.62,.72,.85,1); w.node_tree.nodes['Background'].inputs[1].default_value=1.0
s=bpy.data.lights.new('s','SUN'); s.energy=3.2; s.angle=.02; o=bpy.data.objects.new('s',s); sc.collection.objects.link(o)
c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); sc.camera=co
big=[h for h in hits if h[6]==2]; f=big[len(big)//2] if big else hits[0]; at=V((f[0],f[2],f[1]))
if part=='tail': look=at if close else V((0,at.y*.0,-0.2)); eye=(at+V((-2.0,-.6,-.5))) if close else V((-8.6,-2.2,-1.5)); up=V((0,-1,0)); o.rotation_mode='QUATERNION'; o.rotation_quaternion=V((.8,.5,-.3)).to_track_quat('-Z','Y')
look=at if close else V((0,0,.6)); d=(look-eye).normalized()
from mathutils import Matrix
z=-d; x=up.cross(z).normalized(); y=z.cross(x); co.matrix_world=Matrix.Translation(eye)@Matrix((x,y,z)).transposed().to_4x4(); c.lens=38 if close else 42
sc.render.engine='CYCLES'; sc.cycles.samples=24; sc.cycles.use_denoising=True; sc.render.resolution_x,sc.render.resolution_y=(1100,700); sc.view_settings.view_transform='Standard'; sc.render.filepath=out; bpy.ops.render.render(write_still=True)
