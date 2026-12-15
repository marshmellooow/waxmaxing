using System;
using System.Collections.Generic;

namespace WaxMaxing.Domain
{
    // One undo record per gesture, even if an imprint changes many grid cells.
    public sealed class WorkshopHistory<T> where T:struct,IEquatable<T>
    {
        const int Capacity=48;
        readonly List<T> changes=new List<T>(Capacity+1);
        int cursor;
        public bool CanUndo { get {return cursor>0;} }
        public bool CanRedo { get {return cursor+1<changes.Count;} }
        public void Clear(T initial)
        {
            changes.Clear(); changes.Add(initial); cursor=0;
        }
        public void Edit(T value,bool continueStroke=false)
        {
            if(changes.Count==0) {Clear(value);return;}
            if(changes[cursor].Equals(value)) return;
            if(CanRedo) changes.RemoveRange(cursor+1,changes.Count-1-cursor);
            if(continueStroke && cursor>0)
            {
                changes[cursor]=value;
                return;
            }
            if(changes.Count>Capacity) changes.RemoveAt(0);
            changes.Add(value);
            cursor=changes.Count-1;
        }
        public T Step(bool forward)
        {
            if(forward && CanRedo) cursor++;
            if(!forward && CanUndo) cursor--;
            return changes[cursor];
        }
    }

    public static class WorkshopPatterns
    {
        // Walk from cell centre to cell centre. Crossing times use integer
        // ratios, so reversing a drag visits exactly the same squares even
        // when a segment goes through a corner. A click visits one square.
        public static BladeProfile Stroke(BladeProfile profile,int from,int to,bool carve,bool mirror)
        {
            const int w=BladeProfile.Columns,n=w*BladeProfile.Rows;
            if((uint)from>=n || (uint)to>=n) return profile;
            int x=from%w,y=from/w;
            int dx=to%w-x,dy=to/w-y;
            int sx=Math.Sign(dx),sy=Math.Sign(dy);
            dx=Math.Abs(dx);dy=Math.Abs(dy);
            int ix=0,iy=0;
            for(;;)
            {
                profile=profile.WithCell(x,y,carve);
                if(mirror) profile=profile.WithCell(w-1-x,y,carve);
                if(ix==dx && iy==dy) return profile;
                int tx=(ix*2+1)*dy,ty=(iy*2+1)*dx;
                if(tx<ty || (tx==ty && sx>0)) {x+=sx;ix++;}
                else {y+=sy;iy++;}
            }
        }

        // Read from the tip towards the grip, just as on screen.
        public static BladeProfile FromTop(params string[] rows)
        {
            if(rows.Length!=BladeProfile.Rows) throw new ArgumentException("Reihen");
            int bits=0;
            foreach(string row in rows)
            {
                if(row.Length!=BladeProfile.Columns) throw new ArgumentException("Spalten");
                bits<<=BladeProfile.Columns;
                for(int x=0;x<row.Length;x++) if(row[x]=='#') bits|=1<<x;
            }
            return new BladeProfile(bits);
        }
        public static readonly BladeProfile[] Samples={
            FromTop(".#...#.",".#...#.",".#...#.",".#...#."),
            FromTop("...#...","..###..",".#####.","..###.."),
            FromTop("#..#..#","#..#..#","##.#.##","#######"),
            FromTop(".##.##.","#######",".#####.","..###.."),
            FromTop("..#....",".###..#","##.####","#...##."),
            FromTop("#######","#.....#","#.....#","#######")
        };
        public static BladeProfile Reflect(BladeProfile src)
        {
            var next=default(BladeProfile);
            for(int y=0;y<BladeProfile.Rows;y++)
                for(int x=0;x<BladeProfile.Columns;x++)
                    if(src.Has(x,y)) next=next.WithCell(BladeProfile.Columns-1-x,y,true);
            return next;
        }
    }
}
