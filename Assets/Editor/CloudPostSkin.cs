using System.IO;
using UnityEditor;
using UnityEngine;

// A single stretchable strip in each direction. Keep rivets and outlines in
// the four 24 px corners. Each 56 px texture fits one 64 px padded region.
internal static class CloudPostSkin
{
    public const int Size = 56;
    public const int Edge = 24;
    public const string Root = "Assets/Atlas/skin/";
    public static readonly string[] Names = { "ledger", "enamel", "ticket", "socket", "keycap", "locator", "paper" };

    [MenuItem("Tools/CK/Cloud Post/Regenerate UI skin and build cargo")]
    static void Generate()
    {
        Directory.CreateDirectory(Root);
        var tex = new Texture2D(Size,Size,TextureFormat.RGBA32,false);
        try
        {
            var pixels = new Color[Size*Size];
            foreach (var name in Names)
            {
                for (int y=0;y<Size;y++)
                for (int x=0;x<Size;x++)
                {
                    Color sum=Color.clear;
                    for(int sy=0;sy<4;sy++)
                    for(int sx=0;sx<4;sx++)
                    {
                        var c=Paint(name,x+(sx+.5f)/4,y+(sy+.5f)/4);
                        sum+=new Color(c.r*c.a,c.g*c.a,c.b*c.a,c.a);
                    }
                    pixels[y*Size+x]=sum.a==0 ? Color.clear :
                        new Color(sum.r/sum.a,sum.g/sum.a,sum.b/sum.a,sum.a/16);
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(Root+name+".png",tex.EncodeToPNG());
            }
        }
        finally { Object.DestroyImmediate(tex); }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        CloudPostCargo.Build();
    }

    static Color C(int hex) => new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
    static Color Gray(float a) => new Color(a,a,a,1);
    static Color Paint(string name,float u,float v)
    {
        float x=Mathf.Min(u,Size-u), y=Mathf.Min(v,Size-v);
        float radius=name=="keycap" || name=="paper" ? 22 : name=="socket" ? 12 : 19;
        float dx=radius-x, dy=radius-y;
        float d=dx>0 && dy>0 ? radius-Mathf.Sqrt(dx*dx+dy*dy) : Mathf.Min(x,y);
        if(d<1) return Color.clear;
        bool bottom=v<Size/2;
        if(name=="locator")
        {
            if(d>11) return Color.clear;
            if(d<3 || d>9) return C(0x673508);
            return d<7 ? C(0xffb000) : C(0xfffd95);
        }
        if(name=="keycap")
        {
            if(d<2.6f) return Gray(.46f);
            if(bottom && y<7) return Gray(.69f);
            if(d<5.6f) return Color.white;
            if(d<7.4f) return Gray(.83f);
            return Gray(.98f);
        }
        if(name=="socket")
        {
            if(d<2) return C(0xfffbed);
            if(d<4) return C(0x966039);
            if(d<7) return bottom?C(0xf6d797):C(0xd39e62);
            return C(0xffefc6);
        }
        if(name=="paper")
        {
            if(d<3) return C(0xb26b2f);
            if(d<6) return bottom?C(0xf0c184):C(0xffedb4);
            return C(0xfff8df);
        }
        bool enamel=name=="enamel";
        bool ticket=name=="ticket";
        if(!ticket)
        {
            float px=x-16,py=y-16;
            float r=Mathf.Sqrt(px*px+py*py);
            if(r<5)
            {
                if(r>3.8f) return C(0x87441b);
                if((px+1)*(px+1)+(py+1)*(py+1)<3) return C(0xfffee2);
                return py>0 ? C(0xf6aa30) : C(0xffda73);
            }
        }
        if(d<3) return C(0x603214);
        if(d<6) return bottom?C(0xba6727):C(0xffdd85);
        if(d<8) return C(0xf5ac45);
        if(d<10) return C(0xffe5a1);
        if(d<12) return enamel?C(0x08293c):C(0xb26b34);
        if(enamel) return d<15?C(0x24546a):C(0x12394d);
        if(ticket && d<16) return C(0xf8cd84);
        if(d<20) return C(0xffe7b2);
        return C(0xffefc9);
    }
}
