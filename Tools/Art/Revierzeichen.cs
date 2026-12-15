// Run from the project root using the .NET Framework compiler, see Revierzeichen.ps1.
// Hand-drawn 24-unit silhouettes. The order follows Sign in ShiftSigns.cs.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

static class Revierzeichen
{
    const int size=96;
    static Graphics g;
    static Pen ink;
    static Brush paint;
    static int cell;
    static void Next()
    {
        g.ResetTransform();
        g.TranslateTransform(cell%8*size,cell/8*size);
        g.ScaleTransform(size/24f,size/24f);
        cell++;
        Width(2.2f);
    }
    static void Width(float f)
    {
        ink.Width=f;
    }
    static PointF[] Points(float[] p)
    {
        var path=new PointF[p.Length/2];
        for(int i=0;i<path.Length;i++) path[i]=new PointF(p[i*2],p[i*2+1]);
        return path;
    }
    static void L(params float[] p) { g.DrawLines(ink,Points(p)); }
    static void C(params float[] p) { g.DrawBeziers(ink,Points(p)); }
    static void F(params float[] p) { g.FillPolygon(paint,Points(p)); }
    static void Ring(float x,float y,float r) { g.DrawEllipse(ink,x-r,y-r,2*r,2*r); }
    static void Dot(float x,float y,float r) { g.FillEllipse(paint,x-r,y-r,2*r,2*r); }
    static void Arc(float x,float y,float r,float a,float sweep) { g.DrawArc(ink,x-r,y-r,r*2,r*2,a,sweep); }
    static void Hollow(Action draw)
    {
        g.CompositingMode=CompositingMode.SourceCopy;
        paint=Brushes.Transparent;
        ink.Color=Color.Transparent;
        draw();
        paint=Brushes.White;
        ink.Color=Color.White;
        g.CompositingMode=CompositingMode.SourceOver;
    }
    static void Box(float x,float y,float w,float h,float r)
    {
        var b=new GraphicsPath();
        b.AddArc(x,y,2*r,2*r,180,90);
        b.AddArc(x+w-2*r,y,2*r,2*r,270,90);
        b.AddArc(x+w-2*r,y+h-2*r,2*r,2*r,0,90);
        b.AddArc(x,y+h-2*r,2*r,2*r,90,90);
        b.CloseFigure();
        g.DrawPath(ink,b);
        b.Dispose();
    }
    public static void Main(string[] args)
    {
        using(var page=new Bitmap(8*size,8*size,PixelFormat.Format32bppArgb))
        using(g=Graphics.FromImage(page))
        using(ink=new Pen(Color.White,2))
        {
            paint=Brushes.White;
            ink.LineJoin=LineJoin.Round;ink.StartCap=ink.EndCap=LineCap.Round;
            g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            Next(); L(3,6,9,3,15,6,21,3,21,18,15,21,9,18,3,21,3,6);L(9,3,9,18);L(15,6,15,21);
            Next(); L(3.5f,7,12,2.5f,20.5f,7,20.5f,17,12,21.5f,3.5f,17,3.5f,7,12,11.5f,20.5f,7);L(12,11.5f,12,21);
            Next(); Ring(12,12,7);L(12,2,12,6);L(12,18,12,22);L(2,12,6,12);L(18,12,22,12);Dot(12,12,2.5f);
            Next(); L(3,9,3,4,8,4);L(16,4,21,4,21,9);L(3,15,3,20,8,20);L(21,15,21,20,16,20);Dot(12,12,2.1f);
            Next(); Width(2.8f);L(4,12,20,12);L(12,4,12,20);
            Next(); Width(2.8f);L(4,12,20,12);
            Next(); F(12,1,21,21,12,16,3,21);Hollow(delegate{F(12,6,17,17,12,14);});
            Next(); F(12,1,21,21,12,17,3,21);

            Next(); var flame=new GraphicsPath();flame.AddBeziers(Points(new float[]{10,1,18,5,14,9,17,11,19,10,19,8,19,8,25,17,18,22,12,22,4,22,1,15,6,9,6,12,8,12,8,12,7,7,12,6,10,1}));g.FillPath(paint,flame);flame.Dispose();
            Hollow(delegate{Dot(12,17,2.8f);F(12,12,14.7f,17,9.3f,17);});
            Next();for(int j=0;j<6;j++){double a=Math.PI*j/3;Dot(12+(float)Math.Sin(a)*6.5f,12+(float)Math.Cos(a)*6.5f,3.9f);}Dot(12,12,6);Hollow(delegate{Dot(12,12,4);});Dot(12,12,1.7f);
            Next(); Box(2.5f,5,19,14.5f,2.8f);L(3,11,21,11);L(7,5,7,19);L(17,5,17,19);Width(3.2f);L(12,11,12,14);
            Next(); Ring(12,12,9);F(13,4.7f,14.5f,10,19.5f,12,13,14,11,19.5f,9.5f,14,4.5f,12,11,10);
            Next(); Box(4,3,16,5,1.6f);L(6,9,6,17,18,17,18,9);L(12,9,12,13);L(9,13,15,13);L(3,21,21,21);
            Next(); L(3,16,3,10,10,10,12,5,17,5,19,11,21,12,21,17,19,17);L(9,17,14,17);Ring(6,17,3);Ring(17,17,3);L(4,10,4,6);
            Next(); L(5,3,5,21);F(5,3,11,2,16,4,22,3,22,14,16,15,11,13,5,14);
            Next(); Dot(12,7.5f,5);Arc(12,22,8,190,160);F(3,21,6,16,12,14,18,16,21,21);

            Next(); Ring(10,10,7);Arc(13,13,8,0,90);L(10,8,10,12);Dot(10,10,1.6f);
            Next(); Box(5,6,14,15,4);L(9,6,9,3,15,3,15,6);L(5,12,3,12,3,17);L(19,12,21,12,21,17);Box(8.5f,14,7,4,1.3f);
            Next(); F(2,9,9,2,16,10,10,16);L(13,13,18,18);Width(4);L(17,17,20,20);
            Next(); Ring(12,5,2.6f);Ring(5,18,2.7f);Ring(19,18,2.7f);L(12,8,12,11,5,11,5,15);L(12,11,19,11,19,15);
            Next(); L(12,6,7,4,2.5f,4,2.5f,18,7,18,12,20,17,18,21.5f,18,21.5f,4,17,4,12,6,12,20);
            Next(); Box(2.5f,4,19,16,2);F(9,7.5f,16.5f,12,9,16.5f);
            Next(); for(int y=6;y<19;y+=6){Dot(4,y,1.5f);L(9,y,20,y);}
            Next(); F(12,2,15,8.5f,22,9,17,14,18.3f,21,12,18,5.7f,21,7,14,2,9,9,8.5f);

            Next(); F(6,3,21,12,6,21);
            Next();Width(4);L(8,5,8,19);L(16,5,16,19);
            Next();Width(2.6f);Arc(12,12,8,-130,285);L(4,4,4.5f,10,10,9);
            Next();Width(2.8f);L(5,5,19,19);L(5,19,19,5);
            Next();Width(2.5f);L(10,5,3,12,10,19);L(3,12,21,12);
            Next();Width(3);L(3,12,9,18,21,5);
            Next();Width(2.5f);L(14,5,21,12,14,19);L(3,12,21,12);
            Next();L(4,6,20,6);L(9,6,9,3,15,3,15,6);L(6,6,7,21,17,21,18,6);Width(1.7f);L(10,10,10,17);L(14,10,14,17);

            Next(); L(9,5,12,2,15,5);L(9,19,12,22,15,19);L(5,9,2,12,5,15);L(19,9,22,12,19,15);L(12,2,12,22);L(2,12,22,12);
            Next(); Box(5.5f,2,13,20,6);Width(2.8f);L(12,6,12,10);
            Next(); Arc(12,12,8.5f,15,132);Arc(12,12,8.5f,195,132);L(3.5f,14,5,18,9,17);L(20.5f,10,19,6,15,7);
            Next(); Ring(5,18,2.7f);Ring(19,6,2.7f);L(7.7f,18,17,18);Arc(17,15,3,-90,180);L(17,12,7,12);Arc(7,9,3,90,180);L(7,6,16,6);
            Next(); Ring(12,12,9.3f);F(17.5f,6.5f,14,14,6.5f,17.5f,10,10);
            Next(); Ring(12,12,9.1f);L(12,6.5f,12,12.5f,16,15);
            Next(); C(2,12,6,3,18,3,22,12,18,21,6,21,2,12);Dot(12,12,3.8f);
            Next(); L(2,8,12,3,22,8,12,13,2,8);L(3,13,12,17,21,13);L(3,17.5f,12,21.5f,21,17.5f);

            Next(); F(14,1,3,14,10.5f,14,9,23,21,9,13,9);
            Next(); Arc(12,10,6,180,180);L(6,10,5.5f,14,3.5f,17,20.5f,17,18.5f,14,18,10);L(12,3,12,4);Arc(12,19,1.8f,5,170);
            Next(); L(9,4,15,4,15,10,20,13,20,16,6,16,6,12,9,10,9,4);L(9,16,9,20);L(16,16,16,20);L(3,20,19,20,21,18);
            Next(); F(2,5,13,5,8,12,12,12,6,19,2,19); F(17,5,22,5,22,19,10,19,16,9,12.5f,9);
            Next();Arc(12,14,9,156,228);L(5,18,19,18);Width(2.5f);L(12,14,17,8);Dot(12,14,2.1f);
            Next();Ring(12,12,9);Width(3.2f);L(9,9,9,15);L(15,9,15,15);
            Next();F(12,2,16,7,16,17,8,17,8,7);F(8,10,3,17,3,21,8,18);F(16,10,21,17,21,21,16,18);Hollow(delegate{Dot(12,9,2.1f);});F(9,19,15,19,12,23);
            Next();L(4,16,4,20,20,20,20,16);L(6,9,12,3,18,9);L(12,3,12,15);

            Next();F(2,9,22,2,15,22,10,14);Hollow(delegate{F(5.5f,15,18,6,9,17);});
            Next();F(12,1,15,9,23,12,15,15,12,23,9,15,1,12,9,9);Hollow(delegate{Dot(12,12,2);});
            Next();Ring(12,12,9.5f);C(9,9,10,5,16,5.5f,15.2f,9.6f,15,11.3f,12,11,12,13.4f);Dot(12,17,1.3f);
            Next();Ring(12,12,7.4f);Ring(12,12,2.9f);Width(3.1f);for(int j=0;j<8;j++){double a=Math.PI*j/4;float x=(float)Math.Sin(a),y=(float)Math.Cos(a);L(12+x*7,12+y*7,12+x*9.5f,12+y*9.5f);}
            Next();L(10,13,10,5,13,5,13,10,19,12,20,15,18,21,10,21,4,14,6,12,10,15);Arc(11.5f,7,5.3f,158,195);
            Next();Box(4.5f,5,15,16,2);Box(8.5f,2,7,5,1.2f);L(8.5f,14,11,16,16,11);
            Next();Arc(12,12,8.8f,9,142);Arc(12,12,8.8f,189,142);L(2,16,4,20,8,19);L(22,8,20,4,16,5);F(10,7,17,12,10,17);
            Next();L(12,3,2,20,22,20,12,3);L(12,9,12,13);Dot(12,16.5f,1.2f);

            Next();L(3,3,17,3,21,7,21,21,3,21,3,3);L(7,3,7,9,15,9,15,4);L(7,21,7,14,17,14,17,21);
            Next();Ring(10,10,7);Width(3);L(15,15,21,21);
            Next();Box(3,3,7,7,1);Box(14,3,7,7,1);Box(3,14,7,7,1);Box(14,14,7,7,1);
            Next();L(2,11,12,3,22,11);L(5,9,5,21,10,21,10,15,14,15,14,21,19,21,19,9);
            Next();Dot(9,8,4.2f);Arc(9,21,6.5f,191,158);F(2.5f,20,5,16,9,14,13,16,15.5f,20);Arc(16,8,3,270,180);Arc(16,19,5,-90,90);
            Next();Arc(8,15,5,45,180);Arc(16,9,5,225,180);L(4.4f,11.4f,7,9);L(11.6f,18.6f,14,16);L(12.4f,5.4f,10,8);L(19.6f,12.6f,17,15);L(9,15,15,9);
            Next();Dot(12,12,5.1f);for(int j=0;j<8;j++){double a=Math.PI*j/4;float x=(float)Math.Sin(a),y=(float)Math.Cos(a);L(12+x*8,12+y*8,12+x*10,12+y*10);}
            Next();Dot(12,14.6f,7.1f);F(12,1.5f,18,11,6,11);Hollow(delegate{Arc(12,14,4,100,70);});
            if(cell!=64) throw new InvalidDataException("Symbolzahl "+cell);
            page.Save(args[0],ImageFormat.Png);
        }
        if(args.Length<2) return;
        // The four seam stamps are a separate strip in WaxField material order.
        // Their silhouettes stay distinct without relying on the layer colour.
        using(var page=new Bitmap(4*size,size,PixelFormat.Format32bppArgb))
        using(g=Graphics.FromImage(page))
        using(ink=new Pen(Color.White,2))
        {
            cell=0;
            paint=Brushes.White;
            ink.LineJoin=LineJoin.Round;ink.StartCap=ink.EndCap=LineCap.Round;
            g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            // Soft wax, honeycomb, two sage leaves and a faceted core.
            Next();Dot(10.5f,14.5f,7.2f);F(10.5f,1.8f,16.9f,11.3f,4.1f,11.3f);
            Hollow(delegate{Arc(10.5f,14.5f,4.2f,103,71);});
            F(19,2,20,5,23,6,20,7,19,10,18,7,15,6,18,5);
            Next();Width(2.1f);
            L(12,2,16.5f,4.6f,16.5f,9.8f,12,12.4f,7.5f,9.8f,7.5f,4.6f,12,2);
            L(7.5f,9.8f,3,12.4f,3,17.6f,7.5f,20.2f,12,17.6f,12,12.4f);
            L(16.5f,9.8f,21,12.4f,21,17.6f,16.5f,20.2f,12,17.6f);
            Next();
            using(var leaves=new GraphicsPath())
            {
                leaves.AddBezier(8,16,5,9,10,4,21,2);
                leaves.AddBezier(21,2,20,12,16,17,8,16);
                leaves.CloseFigure();
                leaves.AddBezier(8,19,3,19,2,15,2,10);
                leaves.AddBezier(2,10,6,12,7,14,8,19);
                leaves.CloseFigure();
                g.FillPath(paint,leaves);
            }
            Width(1.7f);Hollow(delegate{L(8,16,16,7.8f);});Width(2.1f);L(4,21,9,16);
            Next(); L(12,2,20,9,18,17,12,22,6,17,4,9,12,2);
            Width(1.6f);L(4,9,9,10,12,2,15,10,20,9);L(9,10,12,21,15,10,9,10);
            page.Save(args[1],ImageFormat.Png);
        }
    }
}
