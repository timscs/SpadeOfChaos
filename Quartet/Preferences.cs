using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;
public partial class Main {
    bool design,musicMuted,choosing;

    Vector2I chosen;

    FileDialog picker;
    ImageTexture photo;
    bool usePhoto;
    string feedback="";
    const string picture="user://custom-table.png";
    void InitOptions(){
        musicMuted=cfg.GetValue("audio","musicMuted",false).AsBool();
        chosen=cfg.GetValue("display","size",Vector2I.Zero).AsVector2I();
        if(chosen!=Vector2I.Zero&&DisplayModes.Sizes.Contains(chosen)&&DisplayModes.Fits(chosen))Callable.From(ApplySize).CallDeferred();
        picker=new FileDialog{Access=FileDialog.AccessEnum.Filesystem,FileMode=FileDialog.FileModeEnum.OpenFile,
            Title="Choose a table image",UseNativeDialog=true,Filters=new[]{"*.png,*.jpg,*.jpeg,*.webp ; Table images"}};
        AddChild(picker);
        picker.FileSelected+=path=>LoadPhoto(path,true);
        if(FileAccess.FileExists(picture)){
            LoadPhoto(picture,false);
            usePhoto=photo!=null&&cfg.GetValue("look","custom",false).AsBool();
        }
    }
    void LoadPhoto(string path,bool import){
        using var img=Image.LoadFromFile(path);
        if(img==null||img.IsEmpty()){feedback="Unable to read this picture. Try another file.";return;}
        var sz=img.GetSize();
        float factor=Math.Min(sz.X/16f,sz.Y/10f);
        int w=Math.Max(1,(int)(16*factor)),h=Math.Max(1,(int)(10*factor));
        using var crop=img.GetRegion(new Rect2I((sz.X-w)/2,(sz.Y-h)/2,w,h));
        if(w>2560)crop.Resize(2560,1600,Image.Interpolation.Lanczos);
        if(import&&crop.SavePng(picture)!=Error.Ok){feedback="Could not save the image.";return;}
        photo=ImageTexture.CreateFromImage(crop);usePhoto=true;
        if(import){feedback="Picture saved on this computer.";Save();}
    }
    void ApplySize(){
        if(!DisplayModes.Sizes.Contains(chosen)||!DisplayModes.Fits(chosen))return;
        var window=GetWindow();
        int screen=window.CurrentScreen;
        window.Mode=Window.ModeEnum.Windowed;
        var area=DisplayServer.ScreenGetUsableRect(screen);
        window.Borderless=chosen.X>area.Size.X-16||chosen.Y>area.Size.Y-48;
        window.Size=chosen;
        window.Position=window.Borderless?DisplayServer.ScreenGetPosition(screen)+(DisplayServer.ScreenGetSize(screen)-chosen)/2:area.Position+(area.Size-chosen)/2;
        Save();
    }
    void Tabs(){
        for(int j=0;j<2;j++){
            bool brush=j==1,active=brush==design;
            V p=new(1138,204+86*j);
            var hit=R(p,94,74);
            string bg=active?gold:hit.HasPoint(mouse)?"32616a":deep;
            string fg=active?deep:paper;
            Box(p+V.Left*10,114,74,bg,18,gold);
            actions.Add((hit,()=>{design=brush;choosing=false;feedback="";}));
            p.Y-=9;
            if(brush){
                Line(p+new V(-5,4),p+new V(10,-12),fg,7);
                Dot(p+new V(10,-12),3.5f,fg);
                Dot(p+new V(-9,9),6,fg);
                DrawColoredPolygon(new V[]{p+new V(-14,8),p+new V(-18,15),p+new V(-7,14)},C(fg));
                Line(p+new V(-9,0),p+new V(-1,8),bg,2);
            }else{
                for(int k=0;k<8;k++){var d=V.Right.Rotated(k*Mathf.Tau/8);Line(p+d*9,p+d*15,fg,5);}
                Dot(p,12,fg);Dot(p,6,bg);
            }
            Text(brush?"Design":"General",p+V.Down*27,14,fg);
        }
    }
    void DesignPage(){
        Text("Design",new V(720,155),36,gold);
        Box(new V(720,328),364,224,felt[table],14,gold);
        if(usePhoto)DrawTextureRect(photo,new Rect2(545,219,350,218),false);
        Card(new V(672,328),-1);Card(new V(771,328),39);
        Button("Deck     <   "+decks[deck]+"   >",new V(720,506),410,()=>{deck=(deck+1)%3;Save();});
        Button("Table     <   "+(usePhoto?"Custom":tables[table])+"   >",new V(720,577),410,()=>{
            feedback="";
            if(usePhoto){usePhoto=false;table=0;}
            else if(table==3&&photo!=null)usePhoto=true;
            else table=(table+1)%4;
            Save();
        });
        V p=new(965,577);
        Button("",p,54,()=>picker.PopupCenteredRatio(.76f));
        Box(p,30,24,deep,4,paper);Dot(p+new V(7,-5),3,gold);
        Line(p+new V(-12,8),p+new V(-4,-3),paper,3);Line(p+new V(-4,-3),p+new V(8,9),paper,3);
        Text(feedback==""?"Use the picture button to choose a PNG, JPEG or WebP.":feedback,new V(720,642),17,soft);
        Button("Back to Settings",new V(720,722),330,()=>design=false,true);
    }
    static string SizeName(Vector2I size)=>size.X+" × "+size.Y;
    void Resolution(){
        Text("Resolution",new V(574,482),20);
        V field=new(806,482);
        var size=GetWindow().Size;
        Box(field,240,46,deep,10,choosing?gold:soft);
        Text(DisplayModes.Sizes.Contains(size)?SizeName(size):"Custom",field+V.Left*14,19);
        V tip=field+V.Right*93;
        Line(tip+new V(-6,-3),tip+V.Down*3,gold,2);
        Line(tip+new V(6,-3),tip+V.Down*3,gold,2);
        if(!choosing){actions.Add((R(field,240,46),()=>choosing=true));return;}
        actions.Clear();
        actions.Add((new Rect2(0,0,1440,900),()=>choosing=false));
        Box(new V(806,612),244,210,ink,10,gold);
        int row=0;
        foreach(var item in DisplayModes.Sizes){
            V p=new(806,532+40*row++);
            var hit=R(p,232,40);
            bool fits=DisplayModes.Fits(item);
            if(fits && hit.HasPoint(mouse))Box(p,232,40,"26515a",6);
            Text(SizeName(item),p,19,!fits?"789096":item==size?gold:paper);
            if(fits)actions.Add((hit,()=>{chosen=item;choosing=false;ApplySize();}));
        }
    }
}
