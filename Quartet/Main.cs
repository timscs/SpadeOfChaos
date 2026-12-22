using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V=Godot.Vector2;

public partial class Main : Node2D
{
    enum Mode { Menu, Deal, Pass, Play, Take, Score }
    Mode mode;
    Hearts game=new();
    readonly string[] names={"You","Miles","Ella","Duke"};
    readonly string[] decks={"Quartet","Classic","Noir","Night Eyes"}, tables={"Emerald","Midnight","Burgundy","Charcoal","Universe","Mystic","Time","Velvet"};
    readonly string[] felt={"115850","1c4264","682c45","363945","101621","101621","101621","101621"};
    readonly V[] seats={new(720,792),new(106,456),new(720,114),new(1334,434)};
    readonly V[] faces={new(112,751),new(106,183),new(995,97),new(1334,677)};
    readonly V[] played={new(720,502),new(610,414),new(720,326),new(830,414)};
    readonly HashSet<int> marked=new(),received=new();
    readonly List<(Rect2 zone,Action click)> actions=new();
    readonly ConfigFile cfg=new();
    readonly AudioStreamPlayer sound=new(){MaxPolyphony=8};
    readonly AudioStreamWav[] clips=new AudioStreamWav[6];
    int deck,table,speaker=-1,dealt;
    float volume=.8f,time,delay,talking;
    bool mute,settings,drag,confirm,rules;
    string comment="";
    V mouse;
    const string save="user://quartet.cfg";
    public override void _Ready()
    {
        GetTree().AutoAcceptQuit=false;
        GetWindow().MinSize=new Vector2I(800,500);
        cfg.Load(save);
        noChat=cfg.GetValue("play","noChat",false).AsBool();
        noFaces=cfg.GetValue("play","noFaces",false).AsBool();
        noShuffle=cfg.GetValue("audio","noShuffle",false).AsBool(); InitNight();
        deck=Math.Clamp(cfg.GetValue("look","deck5",3).AsInt32(),0,3);
        int previous=cfg.GetValue("look","table5",5).AsInt32();
        table=Array.IndexOf(tables,cfg.GetValue("look","tableName","").AsString());
        if(table<0)table=previous>=0&&previous<4?previous:4;
        volume=Math.Clamp(cfg.GetValue("audio","volume",.8f).AsSingle(),0,1);
        mute=cfg.GetValue("audio","mute",false).AsBool();
        AddChild(sound); AddChild(effects);
        musicLevel=Math.Clamp(cfg.GetValue("audio","music",.28f).AsSingle(),0,1);
        AddChild(music); music.Stream=Sample("Lounge",true);
        AddChild(shuffle); shuffle.Stream=Sample("Shuffle",false);
        for(int i=0;i<6;i++)clips[i]=Clip(i);
        InitOptions(); Gain(); music.Play();
    }
    public override void _Notification(int what){if(what==NotificationWMCloseRequest)QuitGame();}
    async void QuitGame(){
        settings=true; Save(); music.Stop();shuffle.Stop();sound.Stop();
        await ToSignal(GetTree().CreateTimer(.12),SceneTreeTimer.SignalName.Timeout); GetTree().Quit();
    }
    void Save()
    {
        cfg.SetValue("play","noChat",noChat);
        cfg.SetValue("play","noFaces",noFaces);
        cfg.SetValue("audio","noShuffle",noShuffle);
        cfg.SetValue("look","deck5",deck); cfg.SetValue("look","tableName",tables[table]);
        cfg.SetValue("audio","volume",volume); cfg.SetValue("audio","mute",mute);
        cfg.SetValue("audio","musicMuted",musicMuted);

        cfg.SetValue("look","custom5",usePhoto);
        cfg.SetValue("look","photoIndex",photoIndex);
        cfg.SetValue("audio","music",musicLevel); cfg.Save(save); Gain();
    }
    // Generate a papery dealing sound and five plucked notes without asset files.
    AudioStreamWav Clip(int id)
    {
        int length=id==0?1580:8000;
        byte[] data=new byte[length*2];
        float prev=0;
        for(int i=0;i<length;i++){
            float t=i/(float)length;
            prev=prev*.64f+GD.Randf()*.72f-.36f;
            float x=id==0?prev*(MathF.Sin(t*MathF.PI)+MathF.Exp(-60*Math.Abs(t-.69f))):
                MathF.Sin(i*.0746f*MathF.Pow(2,(id-1)*.16667f))*MathF.Exp(-6*t);
            short sample=(short)(x*(id==0?5100:8500));
            data[2*i]=(byte)sample; data[2*i+1]=(byte)(sample>>8);
        }
        return new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=22050,Data=data};
    }
    readonly AudioStreamPlayer music=new(),shuffle=new();
    float musicLevel;
    bool musicDrag,fromSettings;
    AudioStreamWav Sample(string name,bool loop){
        using var stream=typeof(Main).Assembly.GetManifestResourceStream(name);
        byte[] bytes=new byte[stream.Length];stream.ReadExactly(bytes);
        return new AudioStreamWav{MixRate=22050,Data=bytes,Format=AudioStreamWav.FormatEnum.Format16Bits,
            LoopMode=loop?AudioStreamWav.LoopModeEnum.Forward:AudioStreamWav.LoopModeEnum.Disabled,LoopEnd=bytes.Length/2};
    }
    void Gain(){
        float level=mute?0:volume;
        chorus.VolumeDb=effects.VolumeDb=sound.VolumeDb=shuffle.VolumeDb=Mathf.LinearToDb(Math.Max(.00001f,level));
        music.VolumeDb=Mathf.LinearToDb(Math.Max(.00001f,musicMuted?0f:level*musicLevel));
    }
    void Note(int i){
        if(mute||volume==0)return;
        sound.Stream=clips[i]; sound.Play();
    }
    readonly Queue<(int who,string line)> chat=new();
    readonly Queue<int> topics=new();
    int lastTopic=-1;
    int NextTopic(){
        if(topics.Count==0){
            var order=Enumerable.Range(0,banter.Length).ToArray();
            Random.Shared.Shuffle(order);
            if(order[0]==lastTopic)(order[0],order[1])=(order[1],order[0]);
            foreach(int n in order)topics.Enqueue(n);
        }
        return lastTopic=topics.Dequeue();
    }
    readonly string[][] banter={
        new[]{"Anyone for jazz?","Only if you lead.","I was afraid of that."},
        new[]{"Who shuffled?","Why, good hand?","Ask me in a minute."},
        new[]{"Tea after this?","Only if you bake.","I'll bring the biscuits."},
        new[]{"Nice poker face.","Wrong game, pal.","Still works, though."},
        new[]{"Hear that tune?","You're humming it.","Am I in key?"},
        new[]{"Feeling lucky?","I was until you asked."},
        new[]{"Quiet table today.","I'm counting cards.","How far did you get?","Three."},
        new[]{"Moon looks nice.","Don't get ideas.","Too late."},
        new[]{"Who's keeping score?","I am. Want to know?","On second thought…"},
        new[]{"One more song?","Make it a slow one.","I need time to think."},
        new[]{"Any advice?","Keep your score low.","Very helpful."},
        new[]{"You look confident.","It's the hat.","Can I borrow it?"},
        new[]{"Who ate the last biscuit?","Depends. Which biscuit?","The one on your shirt."},
        new[]{"Did you hear that?","The piano?","No, my luck running out."},
        new[]{"Do you play the drums?","Only on the table.","Yes. We noticed."},
        new[]{"I used to play bass.","What happened?","Got tired of carrying it."},
        new[]{"Any requests?","A quiet number.","You're looking at my score."},
        new[]{"Fancy a rematch?","Already?","I'm planning ahead."},
        new[]{"Keep a straight face.","This is my straight face.","Oh dear."},
        new[]{"Ever played for money?","Once. Lost a dollar.","Still paying it off?"},
        new[]{"I need a new strategy.","Tried winning?","That's plan B."},
        new[]{"Is that coffee fresh?","It was this morning.","Which morning?"},
        new[]{"What's for dinner?","Depends who wins.","Toast again, then."},
        new[]{"I dreamt I won last night.","How did you do it?","I woke up too soon."},
        new[]{"Who taught you Hearts?","My gran.","Is she free to coach?"},
        new[]{"I brought my lucky coin.","Does it work?","Ask me after this."},
        new[]{"Nice hat, Miles.","It's his thinking cap.","Needs new batteries."},
        new[]{"Where's the band?","On a break.","We're the interval act."},
        new[]{"I love this table.","It's mutual.","It keeps all my cards."},
        new[]{"How's the weather?","Cloudy.","Chance of hearts?"},
        new[]{"I could use a holiday.","Beach or mountains?","Anywhere without queens."},
        new[]{"I'm writing a song.","What's it called?","Thirteen Reasons to Fold."},
        new[]{"I nearly joined a band.","What did you play?","The doorbell. No answer."},
        new[]{"Do you take sugar?","Two, thanks.","That's my kind of score."},
        new[]{"Did you mark the deck?","Only out of ten.","Solid eight."},
        new[]{"Anyone know a good joke?","My last hand.","That's a bit dark."},
        new[]{"You tapping in time?","I'm counting.","With both feet?"},
        new[]{"Are we playing teams?","Sure. Me and my luck.","So you're on your own."},
        new[]{"I see a pattern.","In the cards?","On the table."},
        new[]{"Do you believe in luck?","Only when I'm winning.","And when you're losing?","Bad shuffling."},
        new[]{"Someone's very quiet.","I'm thinking.","Carry on. I'll wait."},
        new[]{"I can read minds.","What am I thinking?","Something about cards."},
        new[]{"What time is it?","Half past a trick.","My watch says lunch."},
        new[]{"New shoes?","How can you tell?","You stopped squeaking."},
        new[]{"Can you whistle?","Only in tune.","That's a welcome change."},
        new[]{"Have we met before?","At the jazz club?","You owe me a dance!"},
        new[]{"Is that your lucky seat?","It was when I sat down."},
        new[]{"I should write a book.","About winning?","It'd be a short one."},
        new[]{"Tea's gone cold.","Call it iced tea.","Now it costs more."},
        new[]{"What's your best suit?","Navy blue.","I walked into that."},
        new[]{"Do we have a curfew?","Midnight.","One more hand, then."},
        new[]{"Who chose this tune?","I did.","Good choice. Play it twice."},
        new[]{"I fancy a slice of cake.","We're out of forks.","I've got two hands."},
        new[]{"Found my lucky socks.","Both of them?","Different colours, though."},
        new[]{"The cat stole my chair.","Where's the cat now?","Dealing next round."}
    };
    void Exchange(int who,params string[] lines){
        if(Quiet||chat.Count>0)return;
        int other=(who+Random.Shared.Next(1,4))%4;
        for(int j=0;j<lines.Length;j++)chat.Enqueue((j%2==0?who:other,lines[j]));
    }
    void Talk(float dt){
        if(Quiet)return;
        talking-=dt;
        if(mode==Mode.Menu||mode==Mode.Score||talking>0)return;
        if(chat.Count==0&&talking< -6f){
            int n=NextTopic();
            Exchange(n==11?2:n==3?1:Random.Shared.Next(1,4),banter[n]);
        }
        if(chat.Count>0){(speaker,comment)=chat.Dequeue(); talking=4.875f;}
    }
    void Deal(){
        laugh=0;chorus.Stop();
        game.Deal(); marked.Clear(); received.Clear(); dealt=0;
        mode=Mode.Deal; delay=noShuffle?.1f:.95f; if(!noShuffle)shuffle.Play(); chat.Clear(); talking=0;
        Exchange(1+(game.Round-1)%3,banter[NextTopic()]);
    }
    void Pass(){
        if(marked.Count!=3)return;
        var old=game.Hands[0].ToArray();
        game.Pass(marked); marked.Clear();
        received.UnionWith(game.Hands[0].Except(old));
        mode=Mode.Play; delay=.85f; Note(4); Exchange(0,Random.Shared.Next(3) switch {0=>new[]{"Three for you!","Should I be worried?"},1=>new[]{"A little present.","Did you keep the receipt?"},_=>new[]{"Special delivery.","Please be low cards."}});
    }
    void Choose(int c){
        if(mode==Mode.Pass){
            if(!marked.Remove(c)&&marked.Count<3)marked.Add(c);
            Note(1+marked.Count);
        }else if(mode==Mode.Play&&game.Turn==0&&game.Legal().Contains(c))Play(c);
    }
    void Play(int c){
        waiting=0;waveDismissed=false;
        int seat=game.Turn;
        bool first=c>=39&&!game.Broken;
        game.Play(c); received.Remove(c); Note(1+c/13);
        if(c==36){chat.Clear();Exchange(seat,Random.Shared.Next(3) switch {0=>new[]{"Royal delivery!","Can we refuse it?"},1=>new[]{"Here comes trouble.","Thirteen kinds of it!"},_=>new[]{"Your Majesty…","Somebody take a bow."}});}
        else if(first)Exchange(seat,Random.Shared.Next(2)==0?new[]{"Hearts are open!","There goes the peace."}:new[]{"First heart!","That changes things."});
        mode=game.Trick.Count==4?Mode.Take:Mode.Play;
        delay=mode==Mode.Take?1.3f:.64f;
        // Wait until all four cards are known before choosing the three laughing seats.
        if(!noFaces && mode==Mode.Take && game.Trick.Any(m=>m.card==36)){
            unlucky=game.Winner.seat; laugh=delay=1.85f;
            chat.Clear();talking=0;chorus.Play();
        }
    }
    // A single clock controls dealing, CPU moves and trick collection. Settings pause it.
    public override void _Process(double delta){
        float dt=(float)delta; QueueRedraw();
        if(shuffle.StreamPaused!=settings)shuffle.StreamPaused=settings;
        if(chorus.StreamPaused!=settings)chorus.StreamPaused=settings;
        if(!settings){time+=dt;laugh=Math.Max(0,laugh-dt);}
        if(settings)return;
        waiting=mode==Mode.Play&&game.Turn==0?waiting+dt:0;
        UpdateToys(dt); Talk(dt); delay-=dt;
        if(delay>0)return;
        if(mode==Mode.Deal){
            if(dealt<52){dealt++; if(!noShuffle)Note(0); delay=dealt==52?.24f:.056f;}
            else {mode=game.Shift==0?Mode.Play:Mode.Pass;delay=.6f;}
        }else if(mode==Mode.Play&&game.Turn!=0)Play(game.Cpu());
        else if(mode==Mode.Take){
            int penalty=game.Collect();
            if(penalty>=13)Exchange(game.Turn,"Thirteen points!","She travels in style.");
            else if(penalty>0&&Random.Shared.Next(3)==0)Exchange(game.Turn,"A little love.","Plenty more to come.");
            else if(penalty==0&&game.Completed%4==0)Exchange(game.Turn,"No points!","Teach me that trick.");
            mode=game.Completed==13?Mode.Score:Mode.Play;delay=.8f;
        }
    }
    void Toggle(){design=false;settings=!settings;rules=confirm=drag=false;Save();actions.Clear();}
    void Slider(){
        float value=Math.Clamp((mouse.X-LeftEdge)/TrackWidth,0,1);
        if(musicDrag)musicLevel=value;else volume=value; Gain();
    }
    void Help(){
        if(confirm)return;
        if(rules){rules=false;settings=fromSettings;}
        else {fromSettings=settings;rules=settings=true;}
        drag=false;Save();actions.Clear();
    }
    public override void _Input(InputEvent e){
        if(picker.Visible)return;
        if(e is InputEventMouseMotion motion)TouchHand(motion.Position);
        if(!settings&&mode!=Mode.Menu&&ToyInput(e))return;
        if(e is InputEventKey k&&k.Pressed&&!k.Echo){
            if(k.Keycode==Key.F10)Help();
            if(k.Keycode==Key.Escape){if(rules)Help();else if(settings&&design)design=false;else Toggle();actions.Clear();}
            if(k.Keycode==Key.F11)GetWindow().Mode=GetWindow().Mode==Window.ModeEnum.Fullscreen?Window.ModeEnum.Windowed:Window.ModeEnum.Fullscreen;
        }
        if(e is InputEventMouseMotion m){mouse=m.Position;if(drag)Slider();}
        if(e is not InputEventMouseButton b||b.ButtonIndex!=MouseButton.Left)return;
        mouse=b.Position;
        if(!b.Pressed){if(drag){drag=false;Save();Note(3);}return;}
        for(int i=actions.Count-1;i>=0;i--){
            var a=actions[i]; if(!a.zone.HasPoint(mouse))continue;
            actions.Clear(); a.click();break;
        }
    }

    // Drawing coordinates refer to a 1440 by 900 canvas. Godot scales input with it.
    Font font=ThemeDB.FallbackFont;
    const string gold="f5cb7e",paper="fff3d8",ink="102a33",deep="09232b",soft="b4d8cf";
    static Color C(string s)=>new(s);
    static Rect2 R(V p,float w,float h)=>new(p-new V(w,h)/2,new V(w,h));
    readonly Dictionary<(string,int,string),StyleBoxFlat> styles=new();
    void Box(V p,float w,float h,string fill,int radius=12,string border=""){
        var key=(fill,radius,border);
        if(!styles.TryGetValue(key,out var style)){
            style=new StyleBoxFlat{BgColor=C(fill),AntiAliasing=true};
            style.SetCornerRadiusAll(radius);
            if(border!=""){style.BorderColor=C(border);style.SetBorderWidthAll(1);}
            styles[key]=style;
        }
        DrawStyleBox(style,R(p,w,h));
    }
    void Text(string s,V p,int size=22,string color=paper){
        if(color==paper||color==gold||color==soft)
            DrawStringOutline(font,p+new V(-font.GetStringSize(s,HorizontalAlignment.Left,-1,size).X/2,(font.GetAscent(size)-font.GetDescent(size))/2),s,HorizontalAlignment.Left,-1,size,4,C("061621cb"));
        float w=font.GetStringSize(s,HorizontalAlignment.Left,-1,size).X;
        DrawString(font,p+new V(-w/2,(font.GetAscent(size)-font.GetDescent(size))/2),s,HorizontalAlignment.Left,-1,size,C(color));
    }
    void Dot(V p,float r,string color)=>DrawCircle(p,r,C(color),true,-1,true);
    void Line(V a,V b,string color,float width=2)=>DrawLine(a,b,C(color),width,true);
    void Button(string s,V p,float w,Action click,bool primary=false,bool on=true,int height=50){
        var rect=R(p,w,height);bool hover=on&&rect.HasPoint(mouse);
        Box(p+V.Down*6,w+2,height,"02161b88",12);
        Box(p+V.Down*4,w,height,on?"876747":"535e4b",11);
        Box(p,w,height,!on?"a1af93":hover?"ffe6ab":primary?"f4cb82":"e3d3ae",11,on?"ffebbd":"b1bfa5");
        Line(p+new V(-w/2+11,3-height/2),p+new V(w/2-11,3-height/2),"ffffff57",1);
        Text(s,p,20,on?"153b39":"33564f");
        if(on)actions.Add((rect,click));
    }
    void Backdrop(){
        DrawRect(new Rect2(0,0,1440,900),C(felt[table]));
        if(usePhoto||table>=4){
            Surface(new Rect2(0,0,1440,900));
            DrawRect(new Rect2(0,0,1440,900),C("00141e18"));
        }
        for(int i=0;i<30;i++){
            float d=i*12;
            DrawArc(new V(720,445),900-d,0,Mathf.Tau,96,new Color(0,.02f,.04f,.035f),13);
        }
        Box(new V(720,450),1404,864,"00000000",30,"e9c37a66");
        foreach(int x in new[]{36,1404})foreach(int y in new[]{36,864})Dot(new V(x,y),3,gold);
    }
    // Vector suit symbols avoid depending on installed Windows fonts.
    void Pip(V p,int suit,float scale,string color){
        if(suit==1){
            DrawColoredPolygon(new[]{p+V.Up*scale,p+V.Right*scale*.76f,p+V.Down*scale,p+V.Left*scale*.76f},C(color));return;
        }
        if(suit==0){
            foreach(V o in new V[]{new(0,-.48f),new(-.46f,.18f),new(.46f,.18f)})Dot(p+o*scale,scale*.46f,color);
        }else{
            float sign=suit==3?1:-1;
            V[] path=new V[64];
            for(int i=0;i<64;i++){
                float a=i*Mathf.Tau/64;
                path[i]=p+new V(MathF.Pow(MathF.Abs(MathF.Sin(a)),3)*MathF.Sign(MathF.Sin(a)),
                    sign*(-13*MathF.Cos(a)+5*MathF.Cos(2*a)+2*MathF.Cos(3*a)+MathF.Cos(4*a))/18)*scale*(sign==1?1:.88f);
            }
            DrawColoredPolygon(path,C(color));
        }
        if(suit!=3)DrawColoredPolygon(new[]{p-new V(0,.15f)*scale,p+new V(-.35f,.96f)*scale,p+new V(.35f,.96f)*scale},C(color));
    }
    void Notes(V p,float z,string color){
        foreach(int side in new[]{-1,1}){
            V a=p+new V(side*12,side*-3)*z;
            Dot(a+new V(-5,12)*z,7*z,color);Line(a+V.Down*12*z,a+V.Up*17*z,color,3*z);
        }
        Line(p+new V(-12,-14)*z,p+new V(12,-20)*z,color,6*z);
    }
    void Card(V p,int c,bool dim=false,bool highlight=false){
        string bg=deck==2?"202039":deck==1?"fffdf7":paper;
        Box(p+new V(1,4),94,132,"00121c60",9);
        if(highlight)Box(p,102,140,gold,11);
        if(deck==3){NightCard(p,c);if(dim)Box(p,94,132,"00051266",8);return;}
        if(c<0){
            Box(p,94,132,new[]{"943846","203f78","302443"}[deck],9,"fae2aa");
            Box(p,82,120,"00000000",6,"efca8eaa");
            for(int j=-2;j<=2;j++)Line(p+new V(-34,j*17+9),p+new V(34,j*17-9),"ffffff36");
            Dot(p,28,deep);Notes(p,1,gold);return;
        }
        int suit=c/13;
        string color=suit%2==1?(deck==2?"ff8792":"c03445"):deck==2?gold:ink;
        string rank="23456789TJQKA"[c%13].ToString().Replace("T","10");
        Box(p,94,132,bg,9,"c6a87b");
        foreach(int j in new[]{1,-1}){
            Text(rank,p+new V(-31,-49)*j,19,color);
            Pip(p+new V(-31,-30)*j,suit,8,color);
        }
        if(deck==0){
            Dot(p,27,suit%2==0?"23726c":"c1424b");
            // Alternate four music emblems across ranks.
            switch(c%13%4){
                case 0: Notes(p,.95f,paper); break;
                case 1:
                    Dot(p,20,ink);Dot(p,13,"344456");Dot(p,7,gold);Dot(p,2,ink);break;
                case 2:
                    Dot(p+new V(-5,11),8,paper);
                    Line(p+new V(2,11),p+new V(2,-17),paper,4);
                    Line(p+new V(2,-16),p+new V(14,-9),paper,5);break;
                default:
                    for(int k=-3;k<=3;k++)Box(p+V.Right*k*5,3,12+20*Math.Abs(MathF.Cos(k*1.2f)),paper,1);
                    break;
            }
            for(int i=-2;i<=2;i++)Line(p+new V(-18,i*3+38),p+new V(18,i*3+32),"bb8a48",1);
        }else Pip(p,suit,25,color);
        if(dim)Box(p,94,132,"00101c66",9);
    }
    // Each portrait has its own silhouette, eye timing and mouth animation.
    void Face(int i,V p){
        if(noFaces)return;
        bool laughing=laugh>0&&i!=unlucky;
        if(laughing)p.Y-=7*Math.Abs(MathF.Sin(14*laugh+i));
        bool struck=retort[i]>0;
        bool speaking=!Quiet&&(struck||speaker==i&&talking>0);
        if(struck)p.X+=18*MathF.Sin(55*retort[i])*Math.Max(0,(retort[i]-4.1f)/.4f);
        bool active=mode==Mode.Play&&game.Turn==i;
        string skin=new[]{"edac78","aa6247","f6bf97","cb8054"}[i];
        string hair=new[]{"68392c","301f2b","802f35","dcd0ae"}[i];
        Dot(p,50,active?gold:"83b1a6"); Dot(p,47,deep);
        p.Y+=1.7f*MathF.Sin(time*2+i*2);
        Dot(p+V.Up*4,38,hair);
        if(i==2){Dot(p+new V(-28,12),15,hair);Dot(p+new V(28,12),15,hair);}
        foreach(int s in new[]{-1,1})Dot(p+new V(32*s,4),7,skin);
        Dot(p+V.Down*4,33,skin);
        if(i==1){Box(p+V.Up*29,61,19,"325462",8);Box(p+V.Up*21,79,6,gold,3);}
        else if(i==3){Dot(p+V.Up*25,16,hair);Dot(p+new V(16,-24),13,hair);}
        else for(int j=-2;j<=2;j++)Dot(p+new V(j*11,-23+j*(i==2?3:-2)),12,hair);
        bool blink=retort[i]>4.2f||(time+i*.81f)%(3.3f+i*.35f)<.13f;
        for(int s=-1;s<=1;s+=2){
            V eye=p+new V(13*s,1);
            if(laughing)DrawArc(eye+V.Down*4,7,3.5f,5.93f,16,C(ink),3,true);
            else if(blink)Line(eye+V.Left*6,eye+V.Right*6,ink,3);
            else{Dot(eye,7,"fffaf0");Dot(eye+new V(MathF.Sin(time*1.5f+i)*2,1),4,ink);Dot(eye+new V(1,-1),1,"ffffff");}
            Line(eye+new V(-6,-10),eye+new V(6,-10+s*(speaking?4:1)),hair,3);
            if(i==0)DrawArc(eye,11,0,Mathf.Tau,24,C(ink),2,true);
            if(i==3)Line(p+new V(0,11),p+new V(s*13,14),hair,6);
        }
        if(laughing){
            Dot(p+V.Down*20,8+2*MathF.Sin(laugh*26+i),"531833");
            Box(p+V.Down*16,13,4,paper,2);
        }
        else if(laugh>0)DrawArc(p+V.Down*29,10,3.8f,5.64f,20,C("66332a"),3,true);
        else if(speaking)Box(p+V.Down*20,16,8+5*MathF.Sin(time*23), "562330",5);
        else DrawArc(p+V.Down*11,11,.72f,2.42f,20,C("66332a"),3,true);
    }
    void Bubble(int i,V p){
        if(Quiet)return;
        string comment=this.comment;
        if(laugh>0)comment=i==unlucky?"Oh no…":new[]{"Ha ha!","Ha ha ha!","Hee hee!","Ho ho!"}[i];
        else if(retort[i]>0)comment=insults[i][Math.Clamp((int)((4.5f-retort[i])/1.5f),0,2)];
        else if(speaker!=i||talking<=0)return;
        int size=18;
        while(size>13&&font.GetStringSize(comment,HorizontalAlignment.Left,-1,size).X>226)size--;
        Box(p,244,44,paper,18); Text(comment,p,size,ink);
    }
    void Menu(){
        if(noFaces){for(int i=0;i<4;i++)Pip(new V(555+110*i,230),i,32,i%2==0?soft:gold);}
        else for(int i=0;i<4;i++)Face(i,new V(525+130*i,208+Math.Abs(i-1.5f)*20));
        Text("Spades of Chaos",new V(720,339),75,gold);
        Text("T H E   C A R D   R O O M",new V(720,408),18,soft);
        // Add another game here when its scene is available.
        Button("Hearts",new V(720,511),340,()=>{game=new();Deal();},true);
        Pip(new V(601,509),3,14,"b32e43");
        Button("Settings",new V(720,580),340,Toggle);
        Button("Exit",new V(720,649),340,QuitGame);
        Text("F10   Help      /      F11   Fullscreen      /      Esc   Settings",new V(720,811),17,soft);
    }
    void Home(){
        laugh=0;chorus.Stop();
        ClearToys();mode=Mode.Menu; settings=rules=confirm=drag=false;
        game=new();talking=0; sound.Stop(); shuffle.Stop();chat.Clear(); Save();
    }
    void Options(){
        actions.Clear(); DrawRect(new Rect2(0,0,1440,900),C("011118c9"));
        if(!confirm&&!rules)Tabs();
        if(design||rules)Box(new V(720,450),750,710,ink,26,gold);
        else Box(new V(720,450),590,confirm?380:mode==Mode.Menu?478:544,ink,24,gold);
        if(rules){
            Text("How to play",new V(720,192),34,gold);
            string[] guide={
                "Keep your score low. Hearts cost one point each.",
                "The queen of spades costs thirteen.",
                "Pass three cards left, right, then across.",
                "Keep your hand every fourth round.",
                "The two of clubs opens. Follow suit if possible.",
                "The highest card in the led suit wins and leads next.",
                "Avoid points on the first trick unless forced.",
                "Lead hearts after one is played or only hearts remain.",
                "Take all 26 points to give each opponent 26 instead.",
                "When anyone reaches 100, the lowest score wins."
            };
            for(int i=0;i<guide.Length;i++)Text(guide[i],new V(720,260+i*38),19,i%2==0?paper:soft);
            Button(fromSettings?"Back to settings":"Close help",new V(720,690),340,Help,true);
            return;
        }
        if(confirm){
            Text("Leave the table?",new V(720,320),36,gold);
            Text("The current match and scores will be lost.",new V(720,390),21);
            Button("Keep playing",new V(720,490),340,Toggle,true);
            Button("Return to Main Menu",new V(720,558),340,Home);
            return;
        }
        if(design){DesignPage();return;}
        int pad=mode==Mode.Menu?33:0;
        Text("Settings",new V(720,220+pad),32,gold);
        Track(false,308+pad,volume);
        Track(true,388+pad,musicLevel);
        CheckRow("Disable shuffle sound",442+pad,noShuffle,()=>{
            noShuffle=!noShuffle;
            if(noShuffle){shuffle.Stop();if(mode==Mode.Deal)sound.Stop();}
        });
        CheckRow("Disable chat",484+pad,noChat,()=>noChat=!noChat);
        CheckRow("Disable characters",526+pad,noFaces,()=>noFaces=!noFaces);
        if(mode!=Mode.Menu)Button("Return to Main Menu",new V(720,598),440,()=>{if(mode==Mode.Score&&game.Over)Home();else confirm=true;},false,true,44);
        int footer=674-pad;
        Line(new V(461,footer-40),new V(979,footer-40),"406169",1);
        Button(mode==Mode.Menu?"Back":"Resume",new V(534,footer),146,Toggle,true,true,40);
        Text("F10 Help",new V(710,footer),17,soft);
        Text("F11 Fullscreen",new V(886,footer),17,soft);
    }
    bool noChat,noFaces,noShuffle;
    bool Quiet=>noChat||noFaces;
    float waiting;
    bool waveDismissed;
    const float HandGap=73;
    // Test the moving cards themselves, including cards that cannot be played.
    void TouchHand(V cursor){
        if(settings||mode!=Mode.Play||game.Turn!=0||waiting<=5||waveDismissed)return;
        int count=game.Hands[0].Count;
        for(int j=0;j<count;j++){
            V centre=seats[0]+new V((j-(count-1)*.5f)*HandGap,-Wave(j));
            if(R(centre,94,132).HasPoint(cursor)){waveDismissed=true;return;}
        }
    }
    // A travelling crest lifts each card in turn. Hit testing uses the same offset.
    float Wave(int index){
        if(waveDismissed||waiting<=5)return 0;
        float phase=(waiting-5-index*.085f)%2.35f;
        if(phase<=0||phase>=.76f)return 0;
        float height=MathF.Sin(Mathf.Pi*phase/.76f);
        return 16*height*height;
    }
    void CheckRow(string title,int y,bool value,Action change){
        V p=new(720,y),q=new(516,y);
        var zone=R(p,454,38);
        bool hover=zone.HasPoint(mouse);
        Box(p,454,38,hover?"254950":"12353c",9);
        Box(q,22,22,value?gold:deep,5,value?gold:soft);
        if(value){
            Line(q+new V(-6,0),q+new V(-2,5),ink,3);
            Line(q+new V(-2,5),q+new V(7,-5),ink,3);
        }
        float w=font.GetStringSize(title,HorizontalAlignment.Left,-1,18).X;
        Text(title,new V(543+w/2,y),18);
        actions.Add((zone,()=>{
            change();
            if(Quiet){chat.Clear();talking=0;speaker=-1;}
            if(noFaces){Array.Clear(retort);laugh=0;chorus.Stop();}
            Save();
        }));
    }
    const float LeftEdge=500,TrackWidth=370;
    void Track(bool song,int y,float v){
        Text((song?"Music":"Master")+" volume     "+Math.Round(v*100)+"%",new V(720,y-34),19);
        Box(new V(LeftEdge+TrackWidth/2,y),TrackWidth,8,"41656a",4);
        if(v>.02f)Box(new V(LeftEdge+TrackWidth*v/2,y),TrackWidth*v,8,gold,4);
        Dot(new V(LeftEdge+TrackWidth*v,y),11,paper);
        actions.Add((R(new V(LeftEdge+TrackWidth/2,y),TrackWidth+28,36),()=>{musicDrag=song;drag=true;Slider();}));
        Icon(new V(916,y),false,song);
    }
    void Icon(V p,bool gear,bool song=false){
        var zone=R(p,48,48);
        string bg=zone.HasPoint(mouse)?"26515a":deep;
        Box(p,48,48,bg,14,"527174");
        if(song)actions.Add((zone,()=>{musicMuted=!musicMuted;Save();}));
        else actions.Add((zone,gear?Toggle:Silence));
        if(gear){
            for(int j=0;j<8;j++){
                V d=V.Right.Rotated(j*Mathf.Tau/8);
                Line(p+d*9,p+d*15,paper,5);
            }
            Dot(p,12,paper);Dot(p,6,bg);return;
        }
        Box(p+V.Left*11,8,12,paper,2);
        DrawColoredPolygon(new V[]{p+new V(-10,-5),p+new V(0,-13),p+new V(0,13),p+new V(-10,5)},C(paper));
        if(song?musicMuted||musicLevel==0:mute||volume==0){
            foreach(int d in new[]{-1,1})Line(p+new V(5,d*5),p+new V(15,-d*5),gold,3);
        }else for(int j=0;j<Math.Ceiling((song?musicLevel:volume)*3);j++)DrawArc(p,6+j*5,-.74f,.74f,16,C(paper),2.6f,true);
    }
    void Silence(){mute=!mute;Save();Note(3);}
    // The maximum row is fourteen cards, including the queen. Keep every rank visible.
    void Penalties(int i){
        var cards=game.Captured[i];
        float gap=Math.Min(36,254f/Math.Max(1,cards.Count-1));
        V origin=i==0?new(720,658):new(720,218);
        for(int j=0;j<cards.Count;j++){
            int c=cards[j]; V p=origin+V.Right*((j-(cards.Count-1)*.5f)*gap);
            if(i==1||i==3)p=new V(i==1?212+38*(j/7):1228-38*(j/7),seats[i].Y+(j%7-3)*48);
            Box(p,32,44,paper,5,gold);
            string shade=c==36?ink:"b42640";
            Text(c==36?"Q":"23456789TJQKA"[c%13].ToString().Replace("T","10"),p+V.Up*10,15,shade);
            Pip(p+V.Down*9,c/13,8,shade);
        }
    }
    void Seat(int i){
        Face(i,faces[i]);
        V label=faces[i]+V.Down*(noFaces?0:70);
        Text(names[i]+"   "+game.Total[i],label,21,gold);
        Text("Round  +"+game.Points[i],label+V.Down*25,17,soft);
        Bubble(i,i switch {0=>new(163,656),1=>new(289,178),2=>new(1120,239),_=>new(1150,660)});
        Penalties(i);
        var h=game.Hands[i];
        bool side=i==1||i==3; float gap=i==0?HandGap:15;
        bool myMove=mode==Mode.Play&&game.Turn==0;
        var legal=myMove&&i==0?game.Legal():null;
        for(int j=0;j<h.Count;j++){
            int c=h[j];
            V p=seats[i]+(side?V.Down:V.Right)*((j-(h.Count-1)*.5f)*gap);
            if(mode==Mode.Deal){
                int age=dealt-1-(4*j+(i+3)%4);
                if(age<0)break;
                float step=dealt==52?.24f:.056f;
                float t=Math.Clamp((age*.056f+step-delay)/.22f,0,1);
                p=new V(720,430).Lerp(p,1-(1-t)*(1-t));
            }
            bool sel=i==0&&marked.Contains(c);
            bool enabled=i==0&&(mode==Mode.Pass&&(sel||marked.Count<3)||myMove&&legal.Contains(c));
            if(i==0&&mode!=Mode.Deal){
                if(sel)p.Y-=20;
                if(myMove)p.Y-=Wave(j);
                float w=j==h.Count-1?94:gap;
                var hit=new Rect2(p.X-47,p.Y-66,w,132);
                if(enabled){
                    actions.Add((hit,()=>Choose(c)));
                    if(hit.HasPoint(mouse))p.Y-=7;
                }
            }
            if(side){DrawSetTransform(p,Mathf.Pi/2);Card(V.Zero,-1);DrawSetTransform(V.Zero);continue;}
            Card(p,i==0?c:-1,i==0&&!enabled&&(myMove||mode==Mode.Pass),sel||i==0&&received.Contains(c));
        }
    }
    void Score(){
        Box(new V(720,437),650,406,deep,23,gold);
        string winners=string.Join(" & ",names.Where((n,i)=>game.Total[i]==game.Total.Min()));
        Text(game.Over?"Winner  •  "+winners:"Round "+game.Round+" complete",new V(720,276),29,gold);
        Text(game.Moon>=0?names[game.Moon]+" shot the moon!":"Lowest score wins at 100",new V(720,316),18,soft);
        Text("Player",new V(555,361),18,soft);Text("Round",new V(720,361),18,soft);Text("Total",new V(885,361),18,soft);
        for(int i=0;i<4;i++){
            int y=403+40*i;
            Text(names[i],new V(555,y));Text("+"+game.Points[i],new V(720,y));Text(game.Total[i].ToString(),new V(885,y),22,gold);
        }
        Button(game.Over?"Return to Main Menu":"Next round",new V(720,588),300,()=>{if(game.Over)Home();else Deal();},true);
    }
    void Table(){
        Text("HEARTS   /   "+game.Round,new V(144,65),23,gold);
        Text(game.Broken?"Hearts broken":"Hearts unbroken",new V(144,98),17,soft);
        Icon(new V(1280,67),false); Icon(new V(1344,67),true);
        for(int i=3;i>=0;i--)Seat(i);
        if(mode==Mode.Score){Score();return;}
        if(mode==Mode.Pass){
            Text("Pass "+new[]{"","left","across","right"}[game.Shift],new V(720,359),33,gold);
            Text("To "+names[game.Shift],new V(720,413),21);
            Button($"Pass cards · {marked.Count}/3",new V(720,488),244,Pass,true,marked.Count==3);
            return;
        }
        foreach(var move in game.Trick)Card(played[move.seat],move.card,false,mode==Mode.Take&&move.seat==game.Winner.seat);
        string status=mode==Mode.Deal?"Dealing…":mode==Mode.Take?names[game.Winner.seat]+(game.Winner.seat==0?" take":" takes")+" the trick":
            game.Turn!=0?names[game.Turn]+" is thinking…":game.Hands[0].Contains(0)?"Lead the two of clubs":game.Trick.Count==0?"Your lead":"Your turn";
        Text(status,new V(720,608),24,gold);
        if(received.Count>0)Text("Gold marks received cards",new V(1000,607),16,soft);
    }
    public override void _Draw(){
        actions.Clear();Backdrop();
        if(mode==Mode.Menu)Menu();else {Table();DrawToys();}
        if(settings)Options();
        Text("v8.0",new V(1390,866),15,"ffefd78a");
    }
}
