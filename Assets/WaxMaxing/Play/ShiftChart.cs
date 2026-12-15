using System;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        const int ChartWidth=360, ChartHeight=216;
        const int AtlasX=WaxField.DuneWidth/WaxField.Chunk,AtlasZ=WaxField.DuneDepth/WaxField.Chunk;
        readonly int[] chartTiles=new int[AtlasX*AtlasZ];
        WaxField chartSource;
        int nextTile,repaints;
        readonly float[] elevations=new float[ChartWidth*ChartHeight];
        int chartRevision=-1;
        float mapRefresh;
        static readonly Color32 MapTeal=new Color32(45,101,96,255), MapRed=new Color32(186,65,41,255);
        void SelectMap()
        {
            if(chartSource==field) return;
            if(relief!=null) { relief.Dispose();relief=null; }
            chartSource=field;
            chartRevision=-1; mapRefresh=0; nextTile=0;
            for(int i=0;i<chartTiles.Length;i++) chartTiles[i]=-1;
        }

        void WarmMap()
        {
            SelectMap();
            if(nextTile>=chartTiles.Length) return;
            int limit=Math.Min(nextTile+4,chartTiles.Length);
            while(nextTile<limit) SurveySquare(nextTile++);
        }

        void PrepareChart()
        {
            SelectMap();
            if(chartRevision>=0 && (chartRevision==field.Revision || Time.unscaledTime<mapRefresh)) return;
            chartRevision=field.Revision;
            mapRefresh=Time.unscaledTime+.55f;
            repaints=0;
            for(int i=0;i<chartTiles.Length;i++) SurveySquare(i);
            nextTile=chartTiles.Length;
        }

        // Revision numbers are global. Only a change in this 4 × 4 m column
        // can increase its maximum. All live maps use these same elevations.
        void SurveySquare(int tile)
        {
            int x=tile%AtlasX,z=tile/AtlasX,revision=0;
            if(x<field.ChunksX && z<field.ChunksZ)
                for(int h=0;h<field.ChunksY;h++)
                    revision=Math.Max(revision,field.ChunkRevision(field.ChunkId(x,h,z)));
            if(chartTiles[tile]==revision) return;
            chartTiles[tile]=revision;
            repaints++;
            int x0=Mathf.CeilToInt(x*ChartWidth/(float)AtlasX-.5f),x1=Mathf.CeilToInt((x+1)*ChartWidth/(float)AtlasX-.5f);
            int z0=Mathf.CeilToInt(z*ChartHeight/(float)AtlasZ-.5f),z1=Mathf.CeilToInt((z+1)*ChartHeight/(float)AtlasZ-.5f);
            for(int j=z0;j<z1;j++)
            for(int i=x0;i<x1;i++)
                elevations[i+ChartWidth*j]=FindGround((i+.5f)*100/ChartWidth,(j+.5f)*60/ChartHeight);
        }

        static void ChartInk(float[] elevations,Color32[] ink,int startX,int startZ,int endX,int endZ)
        {
            var ridge=new Color32(255,232,161,255);
            var bed=new Color32(231,126,56,255);
            var sage=new Color32(86,164,143,255);
            var pit=new Color32(109,79,132,255);
            for(int j=startZ;j<endZ;j++)
            for(int i=startX;i<endX;i++)
            {
                int n=i+ChartWidth*j;
                float z=elevations[n],dx=elevations[i>0?n-1:n]-z,dy=elevations[j>0?n-ChartWidth:n]-z;
                var c=Color32.Lerp(bed,ridge,Mathf.InverseLerp(-3f,3f,z));
                if(z< -4) c=Color32.Lerp(bed,sage,Mathf.InverseLerp(-4,-7,z));
                if(z< -8) c=Color32.Lerp(sage,pit,Mathf.InverseLerp(-8,-12,z));
                bool contour=Mathf.FloorToInt(z)!=Mathf.FloorToInt(z+dx) || Mathf.FloorToInt(z)!=Mathf.FloorToInt(z+dy);
                float shade=Mathf.Clamp((dx-dy)*1.32f,-.26f,.27f)-(contour?.128f:0);
                if(i%36==0 || j%36==0) shade-=.079f;
                ink[n]=Color32.Lerp(c,shade>0?Color.white:DraftInk,Mathf.Abs(shade));
            }
        }
        static Vector2 Pin(Rect r,Vector3 p)
        { return new Vector2(r.x+Mathf.Clamp01(p.x/100)*r.width,r.yMax-Mathf.Clamp01(p.z/60)*r.height); }
        static void MapSymbol(Vector2 p,Color color,float radius,bool diamond=false)
        {
            var matrix=GUI.matrix;
            if(diamond) WaxInterface.RotateAbout(p,45);
            CastFace(Square(p,radius*2+3),DraftInk,diamond?1:radius+2);
            CastFace(Square(p,radius*2),color,diamond?1:radius);
            GUI.matrix=matrix;
        }
        void MarkRoute(Vector3 world)
        {
            ClearDestination();
            waypoint=world;
            sound.Cue("die");
        }

        void MarkBloom(Vector3 pos)
        {
            float nearest=float.MaxValue;
            int k=-1;
            for(int i=0;i<flowers.Length;i++)
            {
                if((economy.Picked(i/3)&(1<<(i%3)))!=0) continue;
                float d=(flowers[i]-pos).sqrMagnitude;
                if(d<nearest) {nearest=d;k=i;}
            }
            if(k>=0) MarkFlower(k);
        }
    }
}
