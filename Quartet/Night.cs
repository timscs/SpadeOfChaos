using Godot;
using System;
using System.IO;
using V=Godot.Vector2;
public partial class Main {
    readonly Texture2D[] sheets=new Texture2D[5], surfaces=new Texture2D[4];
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
        for(int i=0;i<surfaces.Length;i++)surfaces[i]=Picture(tables[i+4]);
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
        DrawTextureRect(usePhoto?photo:surfaces[table-4],r,false);
        if(!preview)DrawRect(r,C("06122166"));
    }
    // A breathy, rising "e-he-he" with a softer descending answer.
    static AudioStreamWav LaughTrack(){
        const int rate=22050;
        var samples=new double[rate*3/2];
        var rng=new Random(57);
        double[] starts={.02,.171,.312,.493,.755,.916,1.105};
        double[] notes={315,378,426,388,397,359,318};
        double[] durations={.143,.125,.139,.185,.136,.151,.226};
        double[] strength={.63,.87,1,.79,.73,.57,.36};
        static double Resonance(double f,double centre,double width)=>Math.Exp(-Math.Pow((f-centre)/width,2));
        for(int j=0;j<starts.Length;j++){
            double phase=0,breath=0;
            for(int k=0;k<durations[j]*rate;k++){
                double u=k/(durations[j]*rate);
                double pitch=notes[j]*(.96+.15*Math.Sin(Math.PI*Math.Pow(u,.66))-.19*u*u+.012*Math.Sin(24*u));
                phase+=Math.Tau*pitch/rate;
                double open=Math.Sin(Math.PI*u);
                double vowel=0;
                for(int h=1;h<=12;h++){
                    double f=pitch*h;
                    double weight=.52/Math.Pow(h,1.4)+.38*Resonance(f,465+195*open,170)
                        +.18*Resonance(f,2460-310*open,260)+.065*Resonance(f,3210,310);
                    vowel+=weight*Math.Sin(phase*h);
                }
                breath=.52*breath+.48*(2*rng.NextDouble()-1);
                double voice=Math.Min(1,Math.Max(0,(u-.09)*7));
                samples[(int)(rate*starts[j])+k]+=strength[j]*Math.Pow(open,1.32)*
                    (voice*vowel+breath*(.06+.68*Math.Exp(-Math.Pow((u-.13)/.095,2))));
            }
        }
        // Match half of the v7 laugh's 3422 RMS without affecting other sound channels.
        double energy=0;
        foreach(double s in samples)energy+=s*s;
        double gain=1711/Math.Sqrt(energy/samples.Length);
        byte[] bytes=new byte[samples.Length*2];
        for(int i=0;i<samples.Length;i++){
            short x=(short)Math.Clamp(Math.Round(gain*samples[i]),-32767,32767);
            bytes[2*i]=(byte)x;bytes[2*i+1]=(byte)(x>>8);
        }
        return new AudioStreamWav{Data=bytes,MixRate=rate,Format=AudioStreamWav.FormatEnum.Format16Bits};
    }
}
