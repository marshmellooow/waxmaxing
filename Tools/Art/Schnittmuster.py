"""Shared adjustable patterns for the wax workers and the village guides."""
import math
import bpy
from mathutils import Vector
import WorkerModels as art
from WorkerModels import shell, mesh, rounded, p

TAU=math.tau

def oval(name, center, size, material,segments=16,rings=8):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings,location=p(*center))
    obj=art.setup(bpy.context.object,name,material); obj.scale=p(*size)
    for face in obj.data.polygons: face.use_smooth=True
    return obj

def body_shell(name,rows,finish,sides=20,power=2.3):
    return shell(name,rows,finish,sides,power,axis="y")

def front_depth(rings,x,y,power):
    # Front of the same superellipse rings used for the underlying cloth or face.
    i=next((i for i in range(len(rings)-1) if y<=rings[i+1][0]),len(rings)-2)
    a,b=rings[i:i+2]
    t=max(0,min(1,(y-a[0])/(b[0]-a[0])))
    cx,cz,width,depth=(a[k]+(b[k]-a[k])*t for k in range(1,5))
    return cz+depth*max(0,1-(abs(x-cx)/width)**power)**(1/power)

def cloth_patch(name,rows,surface,lift,mat):
    # Subdivide long panels so the yoke follows the changing curvature
    # over the ribs. The back is bound into the garment on the opposite side.
    n=10; vs=[];sections=[]
    for a,b in zip(rows,rows[1:]):
        segments=max(1,math.ceil(abs(b[0]-a[0])/.029))
        for i in range(segments):
            sections.append(tuple(v+(w-v)*i/segments for v,w in zip(a,b)))
    rows=sections+[rows[-1]]
    for y,l,r in rows:
        for j in range(n+1):
            x=l+(r-l)*j/n
            vs.append((x,y,surface(x,y)+lift))
    count=len(vs)
    vs.extend([(x,y,z-math.copysign(.006,lift)) for x,y,z in vs[:]])
    faces=[]
    for k in range(len(rows)-1):
        for j in range(n):
            a=k*(n+1)+j;quad=(a,a+1,a+n+2,a+n+1)
            faces.extend([quad,tuple(v+count for v in reversed(quad))])
    boundary=(list(range(n+1))+[i*(n+1)+n for i in range(1,len(rows))]+
              list(range(count-2,count-n-2,-1))+[i*(n+1) for i in range(len(rows)-2,0,-1)])
    for a,b in zip(boundary,boundary[1:]+boundary[:1]):faces.append((a,b,b+count,a+count))
    return mesh(name,vs,faces,mat,True)

def plate(name, outline, thickness, material, bevel=.0015):
    """A shallow patch following the surface normal of the coat or face."""
    front=list(outline); n=len(front); back=[(x,y,z-thickness) for x,y,z in front]
    fs=[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    return rounded(mesh(name,front+back,fs,material),bevel,2)

def capsule(name,start,end,stations,material,n=14):
    a=Vector(start); b=Vector(end); d=(b-a).normalized()
    cross=d.cross(Vector((0,0,1))).normalized()
    side=d.cross(cross).normalized()
    coords=[]
    for t,width,depth in stations:
        mid=a.lerp(b,t)
        for i in range(n):
            q=TAU*i/n
            coords.append(tuple(mid+cross*(math.cos(q)*width)+side*(math.sin(q)*depth)))
    faces=[tuple(range(n)),tuple(range(len(coords)-n,len(coords)))]
    for k in range(len(stations)-1):
        for i in range(n):
            j=k*n+i; jj=k*n+(i+1)%n
            faces.append((j,jj,jj+n,j+n))
    return mesh(name,coords,faces,material,True)

def wax_mark(x,y,z,r,metal="hatgold"):
    plate("Cast drop stamp",[(x,y+r,z),(x+r*.49,y+.03*r,z),(x+r*.50,y-r*.38,z),
          (x+r*.31,y-r*.64,z),(x,y-r*.76,z),(x-r*.34,y-r*.64,z),
          (x-r*.53,y-r*.34,z),(x-r*.48,y+.035*r,z)],.0018,metal,.0007)
