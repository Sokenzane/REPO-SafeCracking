"""Bake the atlas and write the Casino Heist BMA1/BMV1 streams."""
import bpy
import gzip
import struct
from math import sqrt, sin, cos, pi
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from model import ROOT, PIVOTS, build
from paint import tiles, SIZE, PAD, atlas, pigments, Image

out=ROOT/'assets'


def tree(parts,names):
    points,triangles=[],[]
    for name,me,_ in parts:
        if name in names:
            off=len(points)
            triangles.extend([tuple(off+j for j in t.vertices) for t in me.loop_triangles])
            points.extend([v.co.copy() for v in me.vertices])
    return BVHTree.FromPolygons(points,triangles,all_triangles=True)


def rays(n,count):
    # Cosine-weighted hemisphere, golden angle sequence.
    x=n.orthogonal().normalized()
    y=n.cross(x)
    for i in range(count):
        a=i*pi*(3-sqrt(5))
        r=sqrt((i+.5)/count)
        yield (x*cos(a)+y*sin(a))*r+n*sqrt(1-r*r)


def obscured(bvh,p,directions,radius):
    total=0
    for v in directions:
        dist=bvh.ray_cast(p,v,radius)[3]
        if dist is not None:
            total+=1-dist/radius
    return total/len(directions)


def panel(key,verts,n):
    # PIL top left, +Y viewed from outside has screen right along -X.
    if key in ('invoice','letter'):
        x=max((a-b for a,b in zip(verts,verts[1:]+verts[:1])),key=lambda v:v.length)
        x.normalize()
        if x.x<0: x=-x
        if key=='invoice' and x.y<0: x=-x
        y=x.cross(n)
    elif abs(n.z)>.95:
        x,y=Vector((-1,0,0)),Vector((0,1,0))
    else:
        y=Vector((0,0,-1))
        x=n.cross(y).normalized()
    u,v=[p.dot(x) for p in verts],[p.dot(y) for p in verts]
    origin=n*verts[0].dot(n)+min(u)*x+min(v)*y
    return origin,x*(max(u)-min(u)),y*(max(v)-min(v))


def shade(key,frame,n,bvh):
    origin,x,y=frame
    _,_,w,h=tiles[key]
    w,h=w-2*PAD,h-2*PAD
    a,b=w//4,h//4
    directions=list(rays(n,40))
    ao=np.empty((b,a),dtype='f')
    for j in range(b):
        row=origin+y*((j+.5)/b)+n*.0006
        for i in range(a):
            p=row+x*((i+.5)/a)
            ao[j,i]=1-.8*obscured(bvh,p,directions,.145)
    return np.asarray(Image.fromarray(ao).resize((w,h),Image.Resampling.BICUBIC)).clip(.25,1)


def pack_uv(key,u,v):
    x,y,w,h=tiles[key]
    return ((x+PAD+.5+min(1,max(0,u))*(w-2*PAD-1))/SIZE,
            1-(y+PAD+.5+min(1,max(0,v))*(h-2*PAD-1))/SIZE)


def bake():
    parts=build()
    walls=tree(parts,('Body','Lamp'))
    lock=tree(parts,('Door','Dial','Handle'))
    shadows={}
    blob=bytearray(b'BMV1'+struct.pack('<i',len(PIVOTS)))
    count=0
    for name,pivot in PIVOTS.items():
        bvh=walls if name in ('Body','Lamp') else lock
        indices,vertices,lookup=[],[],{}
        for group,me,paint in parts:
            if group!=name: continue
            faces={}
            for face in me.polygons:
                key=paint[face.index]
                pts=[me.vertices[i].co for i in face.vertices]
                n=face.normal
                assert face.area>1e-10,(name,key,pts)
                if key in pigments:
                    dirs=list(rays(n,16))
                    # Reuse the metal swatches, varying the V coordinate by
                    # contact shadow and the U coordinate by casting position.
                    centre=face.center
                    uv=[]
                    for p in pts:
                        q=p.lerp(centre,.05)+n*.00065
                        ao=obscured(bvh,q,dirs,.077)
                        u=.5+.46*sin(p.x*37+p.y*63+p.z*47)
                        v=.05+.075*cos(p.z*54-p.x*65)+ao*1.03
                        if key=='glass': v=.9-.7*(p.z-1)/.072
                        uv.append(pack_uv(key,u,v))
                else:
                    frame=panel(key,pts,n)
                    if key not in shadows and key not in ('invoice','letter','dial'):
                        shadows[key]=shade(key,frame,n,bvh)
                    o,u,v=frame
                    uv=[pack_uv(key,(p-o).dot(u)/u.length_squared,(p-o).dot(v)/v.length_squared) for p in pts]
                faces[face.index]=dict(zip(face.vertices,uv))
            for t in me.loop_triangles:
                assert t.area>1e-11,(name,me.name,t.index)
                n=me.polygons[t.polygon_index].normal
                ids=[]
                for i in t.vertices:
                    p=me.vertices[i].co-Vector(pivot)
                    uv=faces[t.polygon_index][i]
                    data=struct.pack('<8f',p.x,p.z,p.y,n.x,n.z,n.y,*uv)
                    if data not in lookup:
                        lookup[data]=len(vertices)
                        vertices.append(data)
                    ids.append(lookup[data])
                indices.extend([ids[0],ids[2],ids[1]])
            me.update()
        count+=len(indices)//3
        blob+=struct.pack('<i',len(name))+name.encode()+struct.pack('<ii',len(vertices),len(indices))
        blob+=b''.join(vertices)+np.asarray(indices,dtype='<i4').tobytes()
        print(name,len(vertices),'vertices',len(indices)//3,'triangles',flush=True)
    assert count<15000
    rgb=atlas(shadows)
    out.mkdir(exist_ok=True)
    for kind,buf in [('atlas',b'BMA1'+struct.pack('<i',SIZE)+rgb[::-1].tobytes()),('mesh',blob)]:
        (out/('safe_'+kind+'.bin.gz')).write_bytes(gzip.compress(buf,mtime=0))
    print(count,'triangles')


if __name__=='__main__':
    bake()
