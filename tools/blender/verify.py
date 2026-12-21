"""Read the Unity streams independently and check the animated assembly."""
import gzip
import io
import struct
from math import radians
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from model import ROOT, PIVOTS


def load():
    raw=gzip.decompress((ROOT/'assets/safe_atlas.bin.gz').read_bytes())
    assert raw[:8]==b'BMA1'+struct.pack('<i',1024)
    rgb=np.frombuffer(raw[8:],'u1').reshape(1024,1024,3)
    f=io.BytesIO(gzip.decompress((ROOT/'assets/safe_mesh.bin.gz').read_bytes()))
    def num():
        return struct.unpack('<I',f.read(4))[0]
    assert f.read(4)==b'BMV1' and num()==5
    meshes={}
    for expected in PIVOTS:
        name=f.read(num()).decode()
        assert name==expected
        vc,ic=num(),num()
        assert 0<vc<65536 and ic%3==0
        data=np.frombuffer(f.read(vc*32),'<f4').reshape(vc,8)
        tri=np.frombuffer(f.read(ic*4),'<i4').reshape(-1,3)
        assert np.isfinite(data).all() and tri.min()>=0 and tri.max()<vc
        assert np.allclose(np.linalg.norm(data[:,3:6],axis=1),1)
        assert np.all((data[:,6:]>=0)&(data[:,6:]<=1))
        a,b,c=data[tri,:3].transpose(1,0,2)
        normals=np.cross(b-a,c-a)
        assert np.all((normals*data[tri[:,0],3:6]).sum(axis=1)>0),name
        meshes[name]=(data[:,[0,2,1]],data[:,6:],tri[:,[0,2,1]])
    assert not f.read() and sum(len(m[2]) for m in meshes.values())<15000
    return rgb,meshes


def check():
    rgb,meshes=load()
    points={k:v[0]+PIVOTS[k] for k,v in meshes.items()}
    for k,v in points.items():
        print(k,len(meshes[k][2]),v.min(0).round(4),v.max(0).round(4))
    assert abs(points['Body'][:,2].min())<1e-6
    # The +Y view has -X on screen right. Sample all tick centres on
    # exported UVs, then count the light runs around the outer scale.
    p,uv,_=meshes['Dial']
    rim=(np.abs(p[:,1])<1e-6)&(uv[:,1]>.675)
    mapping=np.linalg.lstsq(np.c_[p[rim][:,[0,2]],np.ones(rim.sum())],uv[rim],rcond=None)[0]
    a=np.linspace(0,np.pi*2,7200,endpoint=False)
    sample=np.c_[-.0695*np.sin(a),.0695*np.cos(a),np.ones(len(a))]@mapping
    x,y=(sample*1024).astype(int).T
    bright=rgb[y,x,0]>145
    assert (bright&~np.roll(bright,1)).sum()==100
    assert all(bright[i-10:i+11].any() for i in range(72,7200,72)) and bright[0]
    lamp=meshes['Lamp'][1]
    x,y=(lamp*1024).astype(int).T
    assert (np.ptp(rgb[y,x],axis=1)==0).all() and rgb[y,x].min()>120
    hinge=Vector(PIVOTS['Door'])
    def coll(k,angle=0,axis='Z',centre=hinge):
        matrix=Matrix.Rotation(radians(angle),3,axis)
        v=[matrix@(Vector(q)-centre)+centre for q in points[k]]
        return BVHTree.FromPolygons(v,meshes[k][2].tolist(),all_triangles=True)
    body=coll('Body')
    door=coll('Door')
    for key in ('Door','Dial','Handle'):
        errors=[]
        for a in range(106):
            hits=body.overlap(coll(key,a))
            if hits: errors.append((a,len(hits)))
        print('Case vs',key,'contacts',len(errors),errors[:3],errors[-3:])
        if errors:
            a=errors[0][0]
            print('Contact areas at',a, sorted(set(tuple(np.round(points['Body'][meshes['Body'][2][i]].mean(0),2).tolist()) for i,j in body.overlap(coll(key,a))))[:60])
        assert not errors
    for k in ('Dial','Handle'):
        centre=Vector(PIVOTS[k])
        for a in range(0,360 if k=='Dial' else 91,3):
            assert not door.overlap(coll(k,a,'Y',centre)),(k,a)
    # Test the sign separately in Unity coordinates.
    end=Matrix.Rotation(radians(-105),3,'Y')@Vector((.612,0,0))
    assert end.z>.59 and end.x<0
    print('Unity free edge at -105 degrees:',Vector((-.31,.50,.40))+end)
    print('Verified BMA1, BMV1, 100 ticks, neutral bulb, door sweep and control clearance.')


if __name__=='__main__':
    check()
