using Godot;
using System;
using System.Collections.Generic;
using V=Godot.Vector2;

public partial class Main {
    readonly float[] retort=new float[4];
    readonly string[][] insults={
        new[]{"Ow! Wrong face, genius.","That's your own hand.","Get a grip, idiot."},
        new[]{"Hands off, jackass!","Can't win at cards?","Try playing better."},
        new[]{"You absolute muppet.","That's your best move?","Bloody pathetic."},
        new[]{"Cut it out, you rat!","I've met nicer sharks.","Smarter ones, too."}
    };
    class Stick {
        public V position,origin,target;
        public float flight,fuse=-1,burst;
    }
    readonly List<Stick> sticks=new();
    Stick held;
    bool secret;
    int stock;
    V rack=>new(840+Math.Max(0,game.Hands[0].Count-1)*36.5f,810);
    void ClearToys(){
        Array.Clear(retort);stock=0;secret=false;held=null;sticks.Clear();
    }
    bool ToyInput(InputEvent e){
        if(e is InputEventKey k&&k.Pressed&&!k.Echo){
            if(k.Keycode==Key.I&&held==null){
                secret=!secret;actions.Clear();return true;
            }
            if(secret&&k.Keycode==Key.Escape){secret=false;actions.Clear();return true;}
            if(k.Keycode==Key.L&&held!=null&&held.fuse<0){held.fuse=3;Note(0);return true;}
            if(k.Keycode==Key.F10||k.Keycode==Key.Escape)secret=false;
        }
        if(e is InputEventMouseMotion m&&held!=null)held.position=m.Position;
        if(e is not InputEventMouseButton b||!b.Pressed||b.ButtonIndex!=MouseButton.Left)return false;
        mouse=b.Position;
        if(secret){
            if(R(new V(720,466),254,50).HasPoint(mouse))stock=5;
            secret=false;actions.Clear();return true;
        }
        if(held!=null){
            V flick=Input.GetLastMouseVelocity()*.25f;
            if(flick.Length()<45)flick=(new V(720,450)-mouse).Normalized()*120;
            held.origin=mouse;
            held.target=(mouse+flick.LimitLength(360)).Clamp(new V(20,42),new V(1420,870));
            held.flight=.42f;held=null;Note(0);return true;
        }
        if(stock>0&&R(rack,106,68).HasPoint(mouse)){
            stock--;held=new Stick{position=mouse};sticks.Add(held);return true;
        }
        foreach(var s in sticks)
            if(s.fuse<0&&s.flight<=0&&R(s.position,34,64).HasPoint(mouse)){held=s;return true;}
        for(int i=0;i<4;i++)if(!noFaces&&mouse.DistanceTo(faces[i])<=50){
            retort[i]=4.5f;Impact(false);return true;
        }
        return false;
    }
    readonly AudioStreamPlayer effects=new();
    void Impact(bool boom){
        int count=boom?10584:2205;
        byte[] data=new byte[count*2];
        float noise=0;
        for(int j=0;j<count;j++){
            float t=(float)j/count;
            noise=noise*.85f+GD.Randf()-.5f;
            float wave=boom?noise+MathF.Sin(j*(.033f-.012f*t)):2*GD.Randf()-1;
            short sample=(short)(11000*Math.Clamp(wave,-2,2)*MathF.Exp(-6*t));
            data[2*j]=(byte)sample;data[2*j+1]=(byte)(sample>>8);
        }
        effects.Stream=new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=22050,Data=data};
        effects.Play();
    }
    void UpdateToys(float dt){
        for(int i=0;i<4;i++)retort[i]=Math.Max(0,retort[i]-dt);
        for(int i=sticks.Count-1;i>=0;i--){
            var s=sticks[i];
            if(s.burst>0){
                s.burst-=dt;if(s.burst<=0)sticks.RemoveAt(i);
                continue;
            }
            if(s.flight>0){
                s.flight=Math.Max(0,s.flight-dt);
                float t=1-s.flight/.42f;
                s.position=s.origin.Lerp(s.target,t)+V.Up*(4*t*(1-t)*Math.Min(90,Math.Min(s.origin.Y,s.target.Y)-24));
            }
            if(s.fuse>=0&&(s.fuse-=dt)<=0){
                if(held==s)held=null;
                s.burst=.55f;Impact(true);
            }
        }
    }
    void DrawStick(V p,float fuse){
        V cap=p+V.Up*19;
        V end=cap+new V(7,-12)*(fuse<0?1:fuse/3);
        Line(cap,end,"e8c692",3);
        Box(p,15,41,"c42d36",4,"581823");
        Line(p+new V(-4,-16),p+new V(-4,16),"ff8270",2);
        Box(p,15,12,"ffdc93",1);
        Text("T",p,11,ink);
        if(fuse>=0){
            Dot(end,5+2*MathF.Sin(time*60),"ff9226");Dot(end,3,paper);
            Text(Math.Ceiling(fuse).ToString(),p+V.Left*20,18,gold);
        }
    }
    void DrawToys(){
        for(int i=0;i<4;i++)if(retort[i]>4.15f){
            for(int j=0;j<9;j++){
                V d=V.Right.Rotated(j*Mathf.Tau/9);
                Line(faces[i]+d*52,faces[i]+d*67,gold,4);
            }
            Text("SMACK!",faces[i]+V.Up*70,19,gold);
        }
        if(stock>0){
            Box(rack,106,68,deep,12,"527174");
            for(int i=0;i<stock;i++)DrawStick(rack+new V(19*(i-(stock-1)*.5f),5),-1);
        }
        foreach(var s in sticks){
            if(s.burst<=0){
                DrawSetTransform(s.position,s.flight*Mathf.Tau/.42f);
                DrawStick(V.Zero,s.fuse);DrawSetTransform(V.Zero);
            }else{
                float t=1-s.burst/.55f;
                Dot(s.position,28*(1-t),"ffb344");
                for(int j=0;j<24;j++){
                    V d=V.Right.Rotated(j*Mathf.Tau/24)*(55+j%4*15);
                    V tip=s.position+d*(2*t-t*t)+V.Down*32*t*t;
                    Line(tip-d*.18f*(1-t),tip,j%2==0?gold:"ff6045",4*(1-t)+.1f);
                }
            }
        }
        if(secret){
            Box(new V(720,436),310,146,ink,18,gold);
            Text("Secret menu",new V(720,401),23,gold);
            Button("Take fireworks",new V(720,466),254,()=>stock=5,true);
        }
    }
}
