using Godot;
using System;
using System.IO;
using V=Godot.Vector2;
public partial class Main {
    readonly Texture2D[] sheets=new Texture2D[5], surfaces=new Texture2D[2];
    readonly AudioStreamPlayer chorus=new();
    float laugh;
    int unlucky;
    static byte[] Art(string name){
        using var input=typeof(Main).Assembly.GetManifestResourceStream(name);
        using var output=new MemoryStream();
        input.CopyTo(output);return output.ToArray();
    }
    static Texture2D Picture(string name){
        using var img=new Image();
        if(img.LoadWebpFromBuffer(Art(name+".webp"))!=Error.Ok)throw new InvalidDataException(name);
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }
    void InitNight(){
        font=new FontFile{Data=Art("ui.ttf")};
        for(int i=0;i<5;i++)sheets[i]=Picture("s"+i);
        surfaces[0]=Picture("t1"); surfaces[1]=surfaces[0];
        AddChild(chorus);
        chorus.Stream=LaughTrack();
    }
    // The sheets are not identical grids. Each row has its own extent.
    static readonly int[] ids={35,36,37,51,39,40,41,42,43,44,
        45,46,47,48,49,50,25,13,14,15,
        16,17,18,19,20,21,22,23,24,12,
        0,1,2,3,4,5,6,7,8,9,
        38,26,27,28,29,30,31,32,33,34};
    static Rect2 Cell(int n){
        int i=n/10; bool bottom=n%10>=5;
        float x=new float[]{83,159,115,160,127}[i]+n%5*new float[]{383.5f,352.3f,371.8f,353,366}[i];
        float y=(bottom?new[]{597,593,597,596,595}:new[]{64,110,107,108,107})[i];
        return new Rect2(x,y,new[]{348,320,330,316,330}[i],new[]{493,450,bottom?463:448,449,bottom?467:451}[i]);
    }
    void NightCard(V p,int c){
        if(c<0){
            Box(p,94,132,"091828",8,"7fd9ef");
            Box(p,84,122,"102439",6,"9588d5");
            for(int j=-1;j<=1;j+=2){
                for(int k=0;k<3;k++)Line(p+new V(-32,j*(39+k*5)),p+new V(32,j*(39+k*5)),k==1?"9271d9":"3c8495",1);
                DrawArc(p+V.Down*19*j,35,j>0?3.74f:.6f,j>0?5.68f:2.54f,32,C("86edfa"),2,true);
            }
            Dot(p,14,"8462cb");Dot(p,10,"63e4ee");Dot(p,7,"0b1429");Dot(p+new V(3,-3),2,paper);return;
        }
        int n=Array.IndexOf(ids,c);
        if(n>=0){DrawTextureRectRegion(sheets[n/10],R(p,94,132),Cell(n));return;}
        // The two missing club courts borrow the central portraits of the diamond courts.
        Box(p,94,132,"112233",7,"7deae0");
        Box(p,86,124,"112233",5,"42889c");
        var src=Cell(c==10?27:28);
        DrawTextureRectRegion(sheets[2],R(p,62,98),new Rect2(src.Position+new V(92,52),new V(146,352)),C("aaffff"));
        foreach(int j in new[]{1,-1}){
            var q=p+new V(-36,-51)*j;
            Box(q+V.Down*10*j,20,40,"112233",4);
            Text(c==10?"Q":"K",q,17,"a6fff4");Pip(q+V.Down*19*j,0,7,"a6fff4");
        }
    }
    void Surface(Rect2 r,bool preview=false){
        DrawTextureRect(usePhoto?photo:surfaces[table-4],r,false,!usePhoto&&table==5?C("928abe"):Colors.White);
        if(!preview)DrawRect(r,C("06122166"));
    }
    // Three staggered voices, each with its own pitch glide and vowel resonances.
    static AudioStreamWav LaughTrack(){
        byte[] bytes=new byte[2*33075];
        var rng=new Random(42);
        for(int i=0;i<bytes.Length/2;i++){
            double sum=0;
            for(int v=0;v<3;v++){
                double t=i/22050.0-.09*v;
                if(t<0)continue;
                double period=.215+.019*v,u=t%period;
                if(t>=period*5||u>.18)continue;
                double pitch=(142+54*v)*(1.18-.22*t);
                double phase=Math.Tau*pitch*(u-1.5*u*u);
                double env=Math.Pow(Math.Sin(Math.PI*u/.18),1.5)*(1-.55*t);
                double voice=0;
                for(int h=1;h<=14;h++){
                    double f=h*pitch*(1-3*u);
                    voice+=Math.Sin(h*phase)*(.45/h+Math.Exp(-Math.Pow((f-780)/155,2))*.4+.25*Math.Exp(-Math.Pow((f-1240)/180,2)));
                }
                sum+=env*(voice+.09*(rng.NextDouble()-.5));
            }
            short x=(short)(Math.Tanh(sum)*11000);bytes[i*2]=(byte)x;bytes[i*2+1]=(byte)(x>>8);
        }
        return new AudioStreamWav{Data=bytes,MixRate=22050,Format=AudioStreamWav.FormatEnum.Format16Bits};
    }
}
