"""Fitted leather gloves for the studio, work tools and the pouring ladle.
Coordinates are in metres in the tool's reference frame. The right hand has
its thumb towards the blade, four individual curled fingers below the shaft,
and a flat heel that continues into the knitted cuff.
"""
import math
import bpy
from mathutils import Vector

def grip_shadow(name,p,vertices,faces):
    """Add the contact surface to the bake only. A reduced radius keeps
    the wrapped leather distinct from the wood on every size of tool.
    """
    if name=="OpenPalm":return
    box=name in ("LighterGlove","CaseGrip")
    start=len(vertices)
    sides=24
    for end in (-1,1):
        for i in range(sides):
            angle=math.tau*i/sides
            a,b=math.cos(angle),math.sin(angle)
            if box:
                a=math.copysign(abs(a)**.46,a)
                b=math.copysign(abs(b)**.46,b)
                vertices.append(p(.045*a,.056*end+.004,.030*b))
            else:
                vertices.append(p(.026*a,.026*b,.066*end+.025))
    for j in range(sides):
        a,b=start+j,start+(j+1)%sides
        faces.append((a,b,b+sides,a+sides))
    faces.append(tuple(range(start,start+sides)))
    faces.append(tuple(range(start+sides,start+2*sides)))

def build(art,pose,first=False):
    open_hand=pose=="open"
    box=pose=="box"
    p=art.p
    art.FINISH.update({
        "buckskin":("D7A469",.01,.31), "brindle":("946038",.018,.33),
        "chamois":("E9BE82",.016,.375), "edgehide":("754528",.014,.29),
        "goldstitch":("FFD689",.016,.38), "turned":("784023",.035,.388),
        "waxlabel":("19565C",.14,.42)})
    art.DETAIL_GROUPS[1].update(("buckskin","brindle","chamois","edgehide"))
    pieces=[]

    def digit(name,rows,axis):
        # Transport the transverse axis through the curved length of each digit.
        # Avoid an orientation flip at the base joint of the thumb.
        xyz=[Vector(row[:3])*.001 for row in rows]
        section=Vector(axis)
        pts=[]; faces=[]; n=16
        for i,(center,row) in enumerate(zip(xyz,rows)):
            tangent=(xyz[min(i+1,len(rows)-1)]-xyz[max(i-1,0)]).normalized()
            normal=tangent.cross(section).normalized()
            assert normal.length>.99
            section=normal.cross(tangent).normalized()
            for j in range(n):
                a=j*math.tau/n
                pts.append(tuple(center+.001*(math.cos(a)*row[3]*section+math.sin(a)*row[4]*normal)))
                k=len(pts)-1
                if i:
                    l=i*n+(j+1)%n
                    faces.append((k-n,l-n,l,k))
        faces.extend([tuple(range(n)),tuple(range(len(pts)-n,len(pts)))])
        pieces.append(art.mesh(name,pts,faces,"buckskin",True))

    def palm(rows,axis="z"):
        pieces.append(art.shell("Metacarpal web",[[v*.001 for v in r] for r in rows],
                               "buckskin",32,2.4,axis=axis))

    if open_hand:
        # The back of the hand faces away from the thigh. Index finger and
        # thumb are towards the front, the little finger trails the other three.
        palm([(-101,1,1,8,26),(-93,3,1,15,37),(-77,5,0,20,43),
              (-57,5,2,22,44),(-36,3,2,22,41),(-16,1,0,24,36),
              (0,0,0,27,34),(14,0,-1,30,35)],"y")
        for i,(z,L,w,bend,spread) in enumerate([(31,69,11.0,12,4),(10.5,77,11.3,17,1),
                                                 (-10.5,71,10.5,20,-2),(-30,56,9.4,22,-4)]):
            y=-85+(i==3)*6
            digit("Resting finger",[(6,y+19,z*.89,w*1.16,15),(6,y+3,z,w,12.9),
                   (6,y-9,z+spread*.42,w*.94,11.7),(4,y-L*.4,z+spread*.8,w*.89,10.9),
                   (3,y-L*.48,z+spread,w*.94,10.5),(1-bend*.42,y-L*.74,z+spread,w*.81,9.3),
                   (1-bend*.72,y-L*.89,z+spread,w*.8,8.4),(-bend,y-L,z+spread,w*.66,6.7),
                   (-bend-3.1,y-L-3,z+spread,w*.32,3.8),(-bend-4,y-L-4,z+spread,1,1)],(0,0,1))
        digit("Abducted thumb",[(-7,-12,14,18,19),(-11,-28,25,17.1,17.6),
              (-17,-45,37,15.4,15.9),(-19,-56,46,13.3,13.6),(-19,-68,53,12.3,12.5),
              (-21,-81,55,11.7,11.2),(-24,-93,54,10,9.7),(-25,-99,52,7,7),
              (-25,-102,50,2.7,2.7)],(1,0,0))
    elif box:
        palm([(-104,46,-13,32,28),(-88,43,-10,35,29),(-72,38,-8,35,30),
              (-56,41,-5,30,34),(-42,52,-6,25,40),(-29,62,-7,19,44),
              (-8,65,-5,18,46),(12,65,-4,16,43),(28,60,-2,12,33),(35,59,-1,6,16)])
        for y,w,reach in [(29,11.6,39),(6,11.3,42),(-16,10.7,35),(-36,9.3,21)]:
            digit("Finger around lighter",[(64,y-5,0,w*1.17,14.4),(62,y,18,w*1.08,13.0),
                (54,y+2,30,w,11.8),(40,y+3,39,w*.92,10.8),(24,y+4,41,w*.87,10.8),
                (7,y+6,41,w*.9,10.9),(-11,y+7,41,w*.88,10.6),(-reach+7,y+9,39,w*.78,9.1),
                (-reach,y+10,35,w*.73,7.8),(-reach-4,y+11,31,w*.45,4.7),
                (-reach-5,y+11,30,2,2)],(0,1,0))
        thumb=[(43,-5,-65,22,18),(33,5,-57,19,17),(25,20,-48,17.7,15.6),
               (12,34,-44,15.2,14.2),(-1,46,-43,14.2,13.1),(-13,56,-41,12.8,12.4),
               (-21,64,-36,12,11.4),(-26,70,-31,10.7,9.8),(-28,73,-27,6.5,6.2),(-28,74,-25,2.6,2.6)]
        digit("Lighting thumb",thumb,(1,0,0))
    else:
        palm([(-104,46,-13,32,28),(-86,43,-9,34,30),(-69,38,-6,33,32),
              (-54,36,-4,31,34),(-45,39,-4,26,34),(-36,44,-4,21,34),
              (-22,46,-3,19.5,35),(3,47,-2,19.7,36),(24,47,-2,19,36),
              (39,46,-3,18.3,33),(49,45,-6,15,26),(56,44,-7,9,13)])
        # Proximal / middle / distal phalanges. Taper along both axes and
        # stagger the knuckles instead of curling every finger to the same point.
        for z,w,tip,angle in [(43,11.2,13,-3.3),(20.3,11.45,17,-1.9),
                               (-2.4,10.85,13,.4),(-23.1,9.6,6,2.2)]:
            digit("Shaft finger",[(49,-6,z,w*1.18,16),(46,-21,z,w*1.12,14),
                 (36,-30,z+.5,w*1.02,13.1),(22,-36,z+angle*.22,w*.98,11.95),
                 (7,-38,z+angle*.45,w*.92,11.3),(-6,-37,z+angle*.64,w*.9,11.1),
                 (-17,-34,z+angle*.78,w*.88,10.8),(-27,-27,z+angle,w*.9,11.0),
                 (-33,-17,z+angle,w*.87,10.4),(-36,-7,z+angle+.8,w*.82,9.7),
                 (-35,tip-6,z+angle+1.6,w*.79,9.4),(-33,tip,z+angle+2,w*.68,7.8),
                 (-31,tip+3.7,z+angle+2.4,w*.42,4.4),(-30,tip+5,z+angle+3,2,2)],(0,0,1))
        # The two thumb phalanges oppose the index and middle fingers.
        # The palm blends directly into the wrist, without a separate heel.
        thumb=[(38,1,-67,22,17),(31,12,-53,18,16),(22,24,-41,16.9,15.8),
               (11,32,-30,16,14),(0,38,-19,14.7,12.5),(-12,38,-10,14.5,12.8),
               (-22,34,0,13.8,12.3),(-29,29,10,13,11.8),(-32,26,18,12,11),
               (-33,23,26,11,10),(-33,22,31,7,6),(-32,22,33.4,2.4,2.4)]
        digit("Safety thumb",thumb,(1,0,0))

    # Voxel union only in authoring. Skin, welts and leather are one static
    # renderer per glove at runtime. Creases are retained by a small voxel pitch.
    bpy.ops.object.select_all(action="DESELECT")
    for item in pieces:item.select_set(True)
    body=pieces[0]
    bpy.context.view_layer.objects.active=body
    bpy.ops.object.join()
    body.data.remesh_voxel_size=.00096 if first else .0012
    bpy.ops.object.voxel_remesh()
    relax=body.modifiers.new("Blend seams","SMOOTH")
    relax.factor=.74;relax.iterations=5
    bpy.ops.object.modifier_apply(modifier=relax.name)
    reduce=body.modifiers.new("Fitting density","DECIMATE")
    reduce.ratio=min(1.,(11300 if first else 5300)/(2*len(body.data.polygons)))
    bpy.ops.object.modifier_apply(modifier=reduce.name)
    for face in body.data.polygons:face.use_smooth=True
    bpy.context.view_layer.update()

    # Each piece of leather is traced onto the finished sculpt. No seam
    # hovers above a low joint or passes through a moving finger.
    def project(at,d,lift):
        d=Vector(d).normalized()
        ok,hit,normal,_=body.ray_cast(p(*(Vector(at)+d*.10)),p(*-d))
        if not ok:raise RuntimeError("Outside glove %s %s"%(pose,at))
        pt=hit+normal*lift
        return pt.x,pt.z,pt.y

    def cap(t):
        return math.pow(max(.001,1-(2*t-1)**4),.48)

    def pad(name,func,middle,rows=18,cols=10,decorate=True):
        vs=[];fs=[];edges=[[],[]]
        for j in range(rows+1):
            t=j/rows
            half=cap(t)
            for i in range(cols+1):
                u=half*(2*i/cols-1)
                v=func(t,u,.00085)
                vs.append(v)
                if i==0:edges[0].append(v)
                if i==cols:edges[1].append(v)
                if i and j:
                    k=len(vs)-1
                    fs.append((k-cols-2,k-cols-1,k,k-1))
        art.mesh(name,vs,fs,middle,True)
        rim=edges[0]+list(reversed(edges[1]))+[edges[0][0]]
        def line(label,points,w,mat):
            tube=art.hose(label,points,w,mat,1)
            tube.data.resolution_u=1
        line("Rolled edge",rim,.00063 if first else .0008,"edgehide")
        if decorate:
            for j in range(2,rows-1,2):
                for i in (-.81,.81):
                    line("Golden saddle stitch",[func((j+s)/rows,i*cap((j+s)/rows),.0014) for s in (0,.51,1.1)],.00044 if first else .00056,"goldstitch")

    def mark(back):
        # A simple drop stamp visible at full figure scale.
        ring=[(0,.165),(-.157,.410),(-.252,.566),(-.22,.658),(-.13,.731),(0,.75),
              (.13,.731),(.22,.658),(.252,.566),(.157,.41)]
        points=[back(.548,0,.00161)]+[back(v,u*1.44,.00157) for u,v in ring]
        art.mesh("Maker's drop",points,[(0,i+1,(i+1)%10+1) for i in range(10)],"goldstitch",True)

    if open_hand:
        def back(t,u,lift):
            return project((.005,-.014-.061*t,.027*u*(.88+.12*t)),(1,0,0),lift)
        pad("Dorsal reinforcement",back,"brindle")
        mark(back)
    else:
        centres=[Vector(e[:3])*.001 for e in thumb]
        def thumb_tab(t,u,lift):
            k=(1.34+3.46*t) if box else (2.12+4.27*t)
            n=int(k); at=centres[n].lerp(centres[n+1],k-n)
            forward=(centres[n+1]-centres[n]).normalized()
            view=Vector((-.20,.38,-1) if box else (-.65,1,-.28)).normalized()
            side=forward.cross(view).normalized()
            return project(at+side*u*(.0113-.0029*t),view,lift)
        pad("Thumb wear strip",thumb_tab,"brindle",24 if first else 14,10,first)
        if first and not box:
            # Fine inset piping beside each finger. Shorter than the tip, it
            # follows the glove around the knuckle without touching the thumb.
            for z,w,tip,angle in [(43,11.2,13,-3.3),(20.3,11.45,17,-1.9),
                                   (-2.4,10.85,13,.4),(-23.1,9.6,6,2.2)]:
                seam=[]
                for j in range(12):
                    t=j/11
                    y=-26+(tip+25)*t
                    tz=z+angle+1.6*t-w*(.62-.11*t)
                    seam.append(project((-.028,.001*y,.001*tz),(-1,0,0),.00020))
                art.hose("Turned side seam",seam,.0005,"brindle",1).data.resolution_u=1
        if not first:
            def knuckles(t,u,lift):
                if box:return project((.060,.027*u,-.023+.039*t),(1,0,0),lift)
                return project((.044,.017*u,-.036+.071*t),(1,0,0),lift)
            pad("Glove back",knuckles,"brindle",16,10,True)
            if not box:mark(knuckles)
