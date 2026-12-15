using System;

namespace WaxMaxing.World
{
    // One vertical core, cut directly through the current densities. Never
    // touches the mesh or removes material, including for multiplayer guests.
    public struct WaxBore
    {
        public int X,Z,Roof,Ore,Layer;
        public float Overburden { get { return (Roof-Ore)*WaxField.Cell; } }
        public WaxPoint Centre(WaxField field)
        {
            return new WaxPoint((X+.5f)*WaxField.Cell,(Ore+.5f-field.ZeroRow)*WaxField.Cell,(Z+.5f)*WaxField.Cell);
        }
    }

    public static class WaxProspector
    {
        public static bool Core(WaxField field,int x,int z,int layer,out WaxBore bore)
        {
            bore=new WaxBore();
            if((uint)x>=(uint)field.Width || (uint)z>=(uint)field.Depth || (uint)layer>3) return false;
            int roof=-1;
            for(int y=field.Height-1;y>=0;y--)
            {
                if(field.GetDensity(x,y,z)==0) continue;
                if(roof<0) roof=y;
                int material=field.MaterialAt(x,y,z);
                if(material==layer)
                {
                    bore=new WaxBore {X=x,Z=z,Roof=roof,Ore=y,Layer=layer};
                    return true;
                }
                // The four materials are continuous ordered layers in a column.
                if(material>layer) break;
            }
            return false;
        }

        public static bool Recommend(WaxField field,WaxPoint feet,int layer,out WaxBore best)
        {
            best=new WaxBore();
            if((uint)layer>3) return false;
            double score=double.MaxValue;
            // First survey metre grid points. Refine near the promising site.
            // If only a sliver of this layer survives, search the full field.
            for(int pass=0;pass<2;pass++)
            {
                bool near=pass>0 && score<double.MaxValue;
                int loX=near?Math.Max(0,best.X-8):0,hiX=near?Math.Min(field.Width,best.X+9):field.Width;
                int loZ=near?Math.Max(0,best.Z-8):0,hiZ=near?Math.Min(field.Depth,best.Z+9):field.Depth;
                int step=pass==0?4:1;
                for(int z=loZ;z<hiZ;z+=step)
                for(int x=loX;x<hiX;x+=step)
                {
                    WaxBore test;
                    if(!Core(field,x,z,layer,out test)) continue;
                    WaxPoint target=test.Centre(field);
                    float dx=feet.X-target.X,dz=feet.Z-target.Z;
                    double distance=Math.Sqrt(dx*dx+dz*dz);
                    double rise=Math.Abs(feet.Y-target.Y-test.Overburden);
                    // A metre of overburden takes longer than walking an aisle.
                    // Avoid sending a worker across the whole map for one thin cell.
                    double cost=distance+test.Overburden*8+rise*.78;
                    if(field.GetDensity(x,test.Ore,z)<100) cost+=1.2;
                    if(x<3 || z<3 || field.Width-x<=3 || field.Depth-z<=3) cost+=2.4;
                    if(cost>=score) continue;
                    best=test;
                    score=cost;
                }
            }
            return score<double.MaxValue;
        }
    }
}
