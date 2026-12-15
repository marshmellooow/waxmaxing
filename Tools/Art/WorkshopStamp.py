"""Render the Windows icon from the same enamel casting that hangs in the foundry."""
from pathlib import Path
import sys
import bpy
from mathutils import Vector

sys.path.insert(0,str(Path(__file__).resolve().parent))
import WorkerModels as art

root=art.ROOT/"Assets"/"WaxMaxing"
art.OUT=root/"Resources"/"Foundry"
brand=root/"Brand"
brand.mkdir(exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

def casting(label,outline,front,depth,finish,bevel):
    points=[(x,y,z) for z in (front-depth,front) for x,y in outline]
    count=len(outline)
    sides=[(i,(i+1)%count,(i+1)%count+count,i+count) for i in range(count)]
    faces=[tuple(range(count)),tuple(range(count,count*2))]+sides
    return art.rounded(art.mesh(label,points,faces,finish),bevel)

plate=[(-.85,-1),(.82,-1),(1,-.80),(1,.73),(.76,1),(-.80,1),(-1,.79),(-1,-.80)]
casting("Iron rim",plate,.00,.15,"night",.047)
casting("Brass edging",[(x*.978,y*.978) for x,y in plate],.038,.068,"brass",.020)
casting("Teal enamel",[(x*.923,y*.923) for x,y in plate],.062,.050,"lagoon",.027)
w=[(-.82,.48),(-.53,.48),(-.36,-.17),(-.14,.33),(.14,.33),(.36,-.17),(.53,.48),(.82,.48),
   (.54,-.51),(.26,-.51),(0,.031),(-.26,-.51),(-.54,-.51)]
casting("Cast wax W",w,.207,.16,"signal",.027)
for x in (-.65,.65):
    for y in (-.74,.74):
        art.tube("Brass pin",(x,y,.064),(x,y,.095),.032,"brass",n=12)

scene=bpy.context.scene
for mat in bpy.data.materials:
    if mat.name not in art.FINISH: continue
    mat.use_nodes=True
    bsdf=mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value=mat.diffuse_color
    bsdf.inputs["Metallic"].default_value=mat.metallic*.48
    bsdf.inputs["Roughness"].default_value=max(.23,mat.roughness)

def point_at(obj,target):
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat("-Z","Y").to_euler()

for position,energy,color,size in [((2,3.8,4),420,(1,.89,.71),3.4),
                                     ((-3,2,1.4),260,(.71,.87,1),3),
                                     ((2,-1,-2),120,(1,.68,.32),2)]:
    bpy.ops.object.light_add(type="AREA",location=position)
    light=bpy.context.object
    light.data.energy=energy; light.data.color=color; light.data.shape="DISK"; light.data.size=size
    point_at(light,(0,0,0))
bpy.ops.object.camera_add(location=(.32,4.8,.33))
camera=bpy.context.object;point_at(camera,(0,.01,0))
camera.data.type="ORTHO";camera.data.ortho_scale=2.22;scene.camera=camera
scene.render.engine="CYCLES";scene.cycles.samples=32;scene.cycles.use_denoising=True
scene.render.film_transparent=True;scene.render.image_settings.color_mode="RGBA"
scene.render.resolution_x=512;scene.render.resolution_y=512;scene.render.resolution_percentage=100
scene.view_settings.view_transform="Standard"
scene.render.filepath=str(brand/"WorkshopStamp.png")
bpy.ops.render.render(write_still=True)
art.finish("WorkshopStamp")
