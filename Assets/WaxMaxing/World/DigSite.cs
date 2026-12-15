using System;
using System.Collections.Generic;
using WaxMaxing.Domain;

namespace WaxMaxing.World
{
    public sealed class DigFind
    {
        public readonly int Id;
        public readonly FindKind Kind;
        public readonly WaxPoint Position;
        public readonly string Label;
        internal int SupportRevision=-1;
        internal float SupportY;
        public DigFind(int id,FindKind kind,WaxPoint position,string label)
        { Id=id; Kind=kind; Position=position; Label=label; }
    }

    public sealed partial class DigSite
    {
        readonly WaxField field;
        public readonly DigFind[] Finds;
        public DigSite(WaxField field,int buildStage=4)
        {
            if(field==null) throw new ArgumentNullException("field");
            this.field=field;
            Landing=MotorPlot.Landing(field.LayoutSeed);
            survey=new FinaleSurvey(Landing);
            concealed=new FinaleSurvey(Landing);
            var sites=new List<DigFind>();
            Add(sites,1,FindKind.Chest,3.125f,-.375f,1.125f,"Probenkassette");
            if(field.Width>=96)
            {
                Add(sites,2,FindKind.Coins,8.125f,-.625f,2.125f,"Messingmarken");
                Add(sites,3,FindKind.Boost,14.125f,-1.125f,3.125f,"Wärmepatrone");
                Add(sites,4,FindKind.Secret,1.125f,-2.125f,7.125f,"Siegel der ersten Gießerei");
                Add(sites,5,FindKind.Chest,23.125f,-3.125f,2.125f,"Altes Werkzeugdepot");
                Add(sites,6,FindKind.Secret,1.125f,-5.625f,15.125f,"Archiv der Schichtmeister");
                var random=new Random(field.Seed);
                for(int i=0;i<8;i++)
                {
                    float x=CellCenter(random.Next(8,Math.Max(9,field.Width-4)));
                    int oldDepth=field.KeepsClassicFinds?WaxField.ClassicDepth:field.Depth;
                    int oldHeight=field.KeepsClassicFinds?WaxField.ClassicHeight:field.Height;
                    float z=CellCenter(random.Next(8,Math.Max(9,oldDepth-4)));
                    float depth=CellCenter(random.Next(1,Math.Max(2,oldHeight/2)));
                    Add(sites,7+i,i%2==0?FindKind.Boost:FindKind.Coins,x,-depth,z,
                        i%2==0?"Verdichtete Wärmepatrone":"Geprägte Messingmarken");
                }
                if(buildStage>=5)
                {
                    Add(sites,15,FindKind.Chest,2.125f,-6.625f,17.125f,"Kassette der Nachtschicht");
                    Add(sites,16,FindKind.Boost,4.125f,-7.125f,19.125f,"Doppelwandige Thermopatrone");
                    Add(sites,17,FindKind.Secret,1.625f,-7.625f,21.125f,"Siegel des Tiefenwerks");
                    Add(sites,18,FindKind.Chest,3.125f,-9.375f,23.125f,"Werkstattarchiv West");
                    Add(sites,19,FindKind.Coins,2.125f,-10.875f,27.125f,"Bergungsmünzen");
                    Add(sites,20,FindKind.Boost,6.125f,-10.875f,25.125f,"Geschützte Glühpatrone");
                }
                if(buildStage>=6 && field.Dunes) PlaceTreasures(sites);
            }
            Finds=sites.ToArray();
        }
        static float CellCenter(int cell) { return (cell+.5f)*WaxField.Cell; }
        void Add(List<DigFind> sites,int id,FindKind kind,float x,float y,float z,string label)
        {
            if(field.LayoutSeed!=0 && (id==19 || id==20))
            {
                // Both pieces of salvage belong on the side walkway, outside the take-off path.
                x=Landing.Left*WaxField.Cell+(id==19?.875f:5.125f);
                z=Landing.Near*WaxField.Cell+7.125f;
                y=-11.625f;
            }
            else if(field.Dunes && (!field.KeepsClassicFinds || kind==FindKind.Treasure))
            {
                if(id>1 && kind!=FindKind.Treasure)
                {
                    var offset=new Random(unchecked(field.Seed^id*17881));
                    x=Math.Max(.625f,Math.Min((field.Width-3)*WaxField.Cell,x+offset.Next(-5,6)*WaxField.Cell));
                    z=Math.Max(.625f,Math.Min((field.Depth-3)*WaxField.Cell,z+offset.Next(-5,6)*WaxField.Cell));
                }
                y=Math.Max((-field.ZeroRow+3)*WaxField.Cell,field.InitialSurfaceY(x,z)+y);
                y=CellCenter((int)Math.Floor(y/WaxField.Cell));
            }
            if(x<field.Width*WaxField.Cell && z<field.Depth*WaxField.Cell && -y<field.ZeroRow*WaxField.Cell)
                sites.Add(new DigFind(id,kind,new WaxPoint(x,y,z),label));
        }
        void PlaceTreasures(List<DigFind> sites)
        {
            var positions=new Random(unchecked(field.Seed^0x127AC7));
            for(int i=0;i<Economy.TreasureCount;i++)
            {
                int sx=i%4,sz=i/4;
                int x=positions.Next(sx*field.Width/4+8,(sx+1)*field.Width/4-8);
                int z=positions.Next(sz*field.Depth/4+8,(sz+1)*field.Depth/4-8);
                int strata=(i==0?0:positions.Next(4));
                int depth=strata==0?positions.Next(2,6):strata==1?positions.Next(7,15):
                    strata==2?positions.Next(16,29):positions.Next(31,49);
                Add(sites,Economy.FirstTreasure+i,FindKind.Treasure,CellCenter(x),-CellCenter(depth),CellCenter(z),
                    "Loskassette "+(i+1).ToString("00"));
            }
        }
        public WaxPoint SurveyStake(DigFind find)
        {
            float x=find.Position.X+.25f,z=find.Position.Z+.125f;
            return new WaxPoint(x,field.InitialSurfaceY(x,z),z);
        }
        public bool StakeSupported(WaxPoint p)
        {
            int y=field.ZeroRow+(int)Math.Floor(p.Y/WaxField.Cell)-2;
            return field.GetDensity((int)(p.X/WaxField.Cell),y,(int)(p.Z/WaxField.Cell))>65;
        }
        public WaxPoint TreasureRest(DigFind find)
        {
            var p=find.Position;
            if(find.Kind!=FindKind.Treasure) return p;
            if(find.SupportRevision!=field.Revision)
            {
                int x=(int)(p.X/WaxField.Cell),z=(int)(p.Z/WaxField.Cell);
                int below=field.ZeroRow+(int)Math.Floor(p.Y/WaxField.Cell);
                float floor=-field.ZeroRow*WaxField.Cell;
                // The metal foot spans adjacent wax columns. Follow it down if its support is excavated.
                for(int dx=-1;dx<=1;dx++)
                for(int y=below;y>=0;y--)
                {
                    byte wax=field.GetDensity(x+dx,y,z);
                    if(wax<65) continue;
                    floor=Math.Max(floor,(y-field.ZeroRow+wax/255f)*WaxField.Cell);
                    break;
                }
                find.SupportY=Math.Min(p.Y,floor+.20f); find.SupportRevision=field.Revision;
            }
            p.Y=find.SupportY; return p;
        }
        public DigFind Find(int id)
        {
            foreach(var item in Finds) if(item.Id==id) return item;
            return null;
        }
        public bool FindExposed(int id)
        {
            var find=Find(id);
            if(find==null) return false;
            var p=find.Position;
            int x=(int)(p.X/WaxField.Cell), y=field.ZeroRow+(int)Math.Floor(p.Y/WaxField.Cell), z=(int)(p.Z/WaxField.Cell);
            if(field.GetDensity(x,y,z)>=65) return false;
            return field.GetDensity(x,y+1,z)==0 || field.GetDensity(x,y-1,z)==0 ||
                   field.GetDensity(x-1,y,z)==0 || field.GetDensity(x+1,y,z)==0 ||
                   field.GetDensity(x,y,z-1)==0 || field.GetDensity(x,y,z+1)==0;
        }
    }
}
