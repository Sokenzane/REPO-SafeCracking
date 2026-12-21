"""Mournvale cast safe. All dimensions in metres, closed rest pose, +Y outward."""
from math import sin, cos, pi, tau
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
PIVOTS = dict(Body=(0,0,0), Door=(-.31,.40,.50), Dial=(.01,.45,.62),
              Handle=(.17,.45,.38), Lamp=(.28,.30,1.02))
parts = []
node = 'Body'


def shell(loops, material, ends=None, cycle=False):
    """Loft connected bevels, steps or an annular section. Keep each band's pigment."""
    n = len(loops[0])
    faces, paint = [], []
    for i in range(len(loops) if cycle else len(loops)-1):
        a,b = i*n, (i+1)%len(loops)*n
        for j in range(n):
            k = (j+1)%n
            faces.append((a+j,a+k,b+k,b+j))
            paint.append(material if isinstance(material,str) else material[i])
    if not cycle:
        last = n*(len(loops)-1)
        faces += [tuple(range(n)), tuple(range(last,last+n))]
        paint.extend(ends or [paint[0],paint[-1]])
    me = bpy.data.meshes.new(node)
    me.from_pydata([p for ring in loops for p in ring], [], faces)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(me)
    bm.free()
    me.update()
    assert len(me.polygons)==len(paint)
    parts.append((node,me,paint))


def octagon(x,y,c):
    return [(-x+c,-y),(x-c,-y),(x,-y+c),(x,y-c),(x-c,y),(-x+c,y),(-x,y-c),(-x,-y+c)]


def casting(p, profiles, mat, ends=None, vertical=False, cycle=False, angle=0):
    loops = []
    for h,w,d,c in profiles:
        ring=[]
        for x,y in octagon(w/2,d/2,c):
            a,b = x*cos(angle)-y*sin(angle), x*sin(angle)+y*cos(angle)
            ring.append(Vector(p)+Vector((a,h,b) if vertical else (a,b,h)))
        loops.append(ring)
    shell(loops,mat,ends,cycle)


def block(p,w,d,h,c,b,mat,front=False,cap=None,edge=None,angle=0):
    c=min(c,min(w,d)*.33)
    layers = [(-h/2+b,w,d,c),(h/2-b,w,d,c)]
    if b:
        layers=[(-h/2,w-2*b,d-2*b,c*.65)]+layers+[(h/2,w-2*b,d-2*b,c*.65)]
    casting(p,layers,[edge or mat,mat,edge or mat] if b else mat,
            [mat,cap or mat],front,angle=angle)


def turn(p,axis,rows,mat,n=16,ends=None,cycle=False,flute=0):
    z = Vector(axis).normalized()
    x = Vector((1,0,0)) if abs(z.x)<.001 else z.orthogonal().normalized()
    y = z.cross(x)
    ring = [x*cos(tau*j/n)+y*sin(tau*j/n) for j in range(n)]
    shell([[Vector(p)+z*t+v*(r-(j%2)*flute) for j,v in enumerate(ring)]
           for t,r in rows],mat,ends,cycle)


Y,Z = (0,1,0),(0,0,1)


def rivet(p,r=.009,axis=Y,mat='bronze',n=8):
    turn(p,axis,[(-.002,r),(.28*r,r),(.56*r,.68*r)],mat,n)


def case():
    # A continuous jamb wraps into the safe. The recessed back closes the cavity.
    casting((0,0,.50),[(-.353,.766,.839,.027),(-.339,.788,.858,.032),
            (.335,.788,.858,.032),(.36,.773,.849,.023),(.36,.652,.833,.017),
            (.368,.644,.825,.015),(.368,.636,.819,.012),(.356,.630,.816,.011),
            (.278,.630,.816,.011),(.27,.586,.76,.019),(-.322,.586,.76,.019),
            (-.353,.622,.80,.02)],
            ['edge','green','edge','front','bronze','brass','black','iron','black',
             'lining','iron','green'],vertical=True,cycle=True)
    block((0,-.339,.50),.691,.814,.045,.02,.004,'green',True)
    parts[-1][2][-2]='back'
    block((0,-.309,.50),.583,.757,.018,.02,.004,'felt',True,'velvet')
    # Flared plinth, crown and recessed waist under the moulding.
    casting((0,.003,0),[(.05,.761,.679,.035),(.059,.803,.721,.042),(.077,.803,.721,.042),
            (.083,.798,.716,.040),(.09,.789,.708,.036),(.092,.789,.708,.036),
            (.096,.777,.694,.029)],['rust','iron','edge','green','bronze','black'])
    casting((0,.003,0),[(.907,.775,.708,.03),(.913,.793,.718,.034),
            (.929,.793,.718,.034),(.935,.798,.729,.035),(.941,.804,.738,.036),
            (.966,.804,.738,.036),(.982,.779,.713,.029),(.988,.749,.683,.025)],
            ['edge','green','black','brass','green','edge','green'],['iron','top'])
    for s in (-1,1):
        for t in (-1,1):
            casting((s*.311,t*.273,0),[(0,.124,.119,.022),(.009,.137,.127,.028),
                (.027,.131,.121,.023),(.044,.094,.087,.013),(.055,.107,.099,.016),
                (.065,.115,.114,.021)],['black','iron','rust','iron','bronze'])
        # Side raised field, chamfered corner straps and rivets.
        block((s*.392,0,.504),.02,.566,.716,.009,.004,'black')
        block((s*.4,0,.504),.016,.545,.692,.005,.003,'green',edge='edge')
        parts[-1][2][10 if s==1 else 14]='side'
        for z in (.143,.865):
            for y in (-.299,.299):
                rivet((s*.394,y,z),.012,(s,0,0),'rust')
        for z in (.138,.504,.868):
            rivet((s*.352,.36,z),.011,mat='iron')
    # Velvet, one shelf and a worn brass lip.
    for z in (.128,.51,.872):
        block((0,-.043,z),.588,.525,.022,.018,.003,'felt',cap={.128:"floor",.51:"shelf",.872:"felt"}[z])
    block((0,.224,.51),.581,.023,.034,.013,.003,'wood',edge='bronze')
    block((0,.236,.513),.55,.004,.005,.001,0,'brass')
    for s in (-1,1):
        block((s*.278,-.043,.483),.03,.525,.036,.007,.004,'wood')
        for z in (.275,.5,.725):
            block((s*.314,.319,z),.006,.047,.067,.002,0,'black')
    # Old folded invoices, the last sealed letter and dust in the felt.
    for x,y,z,a in [(-.042,.089,.139,-.29),(-.023,.092,.141,.15),
                    (.095,.024,.521,-.48),(.084,.045,.523,-.29),(.076,.062,.525,-.17)]:
        block((x,y,z+.001),.157,.217,.002,.003,0,'paper',cap='invoice',angle=a)
    block((-.117,.137,.529),.194,.118,.016,.005,.002,'paper',cap='letter',angle=.24)
    turn((-.117,.137,.536),Z,[(0,.018),(.004,.016),(.006,.011)],'wax',11)
    for z in (.27,.73):
        # Split knuckles. The middle barrel is on the moving strap.
        for sign in (-1,1):
            block((-.355,.38,z+sign*.056),.064,.047,.038,.008,.004,'iron')
            turn((-.31,.4,z),(0,0,sign),[(.036,.025),(.041,.03),(.073,.03),
                (.079,.025),(.082,.025),(.089,.019)],['brass','iron','bronze','black','brass'],14)
    # Brass guard remains untinted on Body.
    p=(.28,.30,.988)
    turn(p,Z,[(-.005,.051),(.009,.051),(.014,.044),(.018,.044),(.021,.036)],
         ['iron','bronze','brass','black'],20)
    for i in range(6):
        a = tau*i/6
        turn((.28+.035*cos(a),.30+.035*sin(a),1),Z,[(.003,.0034),(.073,.0034)],'brass',6)
    turn(p,Z,[(.078,.041),(.085,.041),(.093,.029),(.096,.012)],['brass','bronze','brass'],18)
    turn(p,Z,[(.042,.038),(.046,.038),(.046,.033),(.042,.033)],'bronze',18,cycle=True)


def door():
    # The hinge cheek tapers clear of both stationary barrels.
    profiles=[(.31,.291,.291,.767,.02),(.318,.302,.302,.79,.023),
              (.365,.302,.302,.79,.023),(.383,.281,.302,.79,.023),
              (.396,.275,.2945,.775,.019),(.4,.273,.2875,.761,.017)]
    shell([[(x+(r-l)/2,y,z+.5) for x,z in octagon((r+l)/2,h/2,c)]
           for y,l,r,h,c in profiles],['iron','green','green','edge','green'],['iron','face'])
    # Inside lock housing, inspection cover and linked bolt stubs.
    block((0,.306,.50),.514,.695,.022,.033,.005,'black',True)
    casting((-.030,0,.50),[(.279,.412,.65,.028),(.288,.43,.668,.034),(.3,.43,.668,.034)],
            ['edge','green'],['inside','green'],True)
    # Bronze guides on a long steel tie bar link the three bolt ends.
    block((.225,.285,.50),.048,.578,.033,.01,.004,'iron',True,edge='rust')
    block((.225,.265,.50),.025,.533,.013,.005,.002,'steel',True)
    for z in (.275,.5,.725):
        block((.225,.263,z),.059,.052,.025,.01,.004,'bronze',True,edge='brass')
        rivet((.225,.25,z),.012,(0,-1,0),'iron',6)
        turn((.212,.329,z),(1,0,0),[(0,.018),(.088,.018),(.093,.015)],'steel',12)
        block((.261,.307,z),.079,.062,.044,.008,.003,'iron',True,edge='rust')
        turn((.17,.29,z),(1,0,0),[(0,.017),(.107,.017)],'steel',10)
    for s in (-1,1):
        for z in (.222,.778):
            rivet((s*.153-.03,.279,z),.013,(0,-1,0),'bronze')
        for z in (.153,.847):
            rivet((s*.246,.4,z),.009,mat='bronze')
    for z in (.27,.73):
        turn((-.31,.40,z),Z,[(-.035,.025),(-.03,.029),(.03,.029),(.035,.025)],
             ['brass','iron','brass'],14)
        block((-.248,.404,z),.13,.052,.025,.012,.004,'iron',True,edge='rust')
        for x in (-.251,-.203):
            rivet((x,.417,z),.009,mat='brass')
    # Recessed combination ring, fixed finial and bright downward index.
    p=PIVOTS['Dial']
    turn(p,Y,[(-.054,.093),(-.043,.098),(-.035,.093),(-.034,.088),(-.028,.085),
              (-.0252,.08)],['black','bronze','brass','iron','black'],40)
    for i in range(4):
        t=tau*(i+.5)/4
        rivet((.01+.09*sin(t),.415,.62+.09*cos(t)),.005,mat='steel')
    for y,w,h,mat in [(.401,.028,.733,'iron'),(.433,.020,.728,'gold')]:
        shell([[(.01-w,v,h),(.01+w,v,h),(.01,v,.701)] for v in (y,y+(.034 if mat=='iron' else .008))],mat)
    turn(PIVOTS['Handle'],Y,[(-.054,.064),(-.044,.064),(-.039,.056),(-.038,.047),
                              (-.034,.04),(-.0282,.033)],['iron','bronze','black','brass','iron'],28)
    for i in range(4):
        a = i*tau/4
        rivet((.17+.053*sin(a),.411,.38+.053*cos(a)),.006,mat='bronze')


def controls():
    global node
    node='Dial'
    p=PIVOTS[node]
    turn(p,Y,[(-.025,.073),(-.021,.080),(-.01,.080),(-.006,.078),(-.002,.078),(0,.075)],
         ['bronze','brass','iron','brass','gold'],64,['iron','dial'])
    turn(p,Y,[(-.001,.032),(.004,.034),(.008,.028),(.014,.028)],['gold','bronze','iron'],32)
    turn(p,Y,[(.012,.03),(.015,.033),(.036,.033),(.039,.03)],
         ['gold','brass','gold'],80,flute=.0028)
    turn(p,Y,[(.038,.029),(.042,.027),(.043,.023),(.046,.019)],
         ['bronze','gold','brass'],32,['iron','bronze'])
    rivet((.01,.496,.62),.012,mat='brass',n=6)
    node='Handle'
    p=Vector(PIVOTS[node])
    turn(p,Y,[(-.028,.024),(.01,.029),(.018,.035),(.041,.035),(.048,.03),(.05,.024)],
         ['iron','bronze','brass','gold','bronze'],20)
    rivet(p+Vector((0,.05,0)),.019,mat='iron',n=6)
    turn(p,Y,[(.018,.085),(.022,.095),(.034,.098),(.043,.093),(.044,.085),(.038,.078),
              (.024,.078)],['bronze','brass','brass','gold','brass','bronze','bronze'],36,cycle=True)
    for i in range(3):
        a=i*tau/3+.21
        v=Vector((sin(a),0,cos(a)))
        turn(p+Vector((0,.03,0)),v,[(.023,.016),(.04,.014),(.069,.009),(.084,.013)],
             ['bronze','brass','brass'],10)
        rivet(p+v*.088+Vector((0,.043,0)),.006,mat='bronze')
    node='Lamp'
    turn(PIVOTS[node],Z,[(-.014,.028),(-.009,.032),(.04,.032),(.048,.029),(.052,.021)],'glass',20)


def build():
    global node
    bpy.ops.wm.read_factory_settings(use_empty=True)
    parts.clear()
    node='Body'
    case()
    node='Door'
    door()
    controls()
    for name in PIVOTS:
        print(name,sum(len(m.loop_triangles) for k,m,_ in parts if k==name))
    return parts
