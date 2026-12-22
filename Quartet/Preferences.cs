using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;
public partial class Main {
    bool design,musicMuted;


    FileDialog picker;
    ImageTexture photo;
    bool usePhoto;
    string feedback="";
    const string picture="user://custom-table.png";
    const string gallery="user://quartet-tables";
    readonly System.Collections.Generic.List<string> imports=new();
    int photoIndex=-1;
    void InitOptions(){
        musicMuted=cfg.GetValue("audio","musicMuted",false).AsBool();
        picker=new FileDialog{Access=FileDialog.AccessEnum.Filesystem,FileMode=FileDialog.FileModeEnum.OpenFile,
            Title="Choose a table image",UseNativeDialog=true,Filters=new[]{"*.png,*.jpg,*.jpeg,*.webp ; Table images"}};
        AddChild(picker);
        picker.FileSelected+=path=>LoadPhoto(path,true);
        if(FileAccess.FileExists(picture))imports.Add(picture);
        if(DirAccess.DirExistsAbsolute(gallery)){
            foreach(var file in DirAccess.GetFilesAt(gallery).OrderBy(x=>x))
                if(file.StartsWith("table-")&&file.EndsWith(".png"))imports.Add(gallery+"/"+file);
        }
        if(imports.Count>0&&cfg.GetValue("look","custom5",false).AsBool())
            SelectPhoto(Math.Clamp(cfg.GetValue("look","photoIndex",0).AsInt32(),0,imports.Count-1));
    }
    void SelectPhoto(int index){
        usePhoto=false;photoIndex=index;
        LoadPhoto(imports[index],false);
    }
    void NextTable(){
        feedback="";
        if(usePhoto){
            if(photoIndex+1<imports.Count)SelectPhoto(photoIndex+1);
            else {usePhoto=false;table=0;}
        }else if(table==tables.Length-1&&imports.Count>0)SelectPhoto(0);
        else table=(table+1)%tables.Length;
        Save();
    }
    void ResetCustom(){
        // Only game-managed copies are tracked here. Never delete the selected originals.
        foreach(var path in imports.ToArray()){
            if(!FileAccess.FileExists(path)||DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path))==Error.Ok)
                imports.Remove(path);
        }
        photo?.Dispose();photo=null;photoIndex=-1;
        if(usePhoto)table=4;
        usePhoto=false;
        feedback=imports.Count==0?"Custom tables cleared. Original files kept.":"Some copies could not be cleared. Try again.";
        Save();
    }
    void LoadPhoto(string path,bool import){
        using var img=Image.LoadFromFile(path);
        if(img==null||img.IsEmpty()){feedback="Unable to read this picture. Try another file.";return;}
        var sz=img.GetSize();
        float factor=Math.Min(sz.X/16f,sz.Y/10f);
        int w=Math.Max(1,(int)(16*factor)),h=Math.Max(1,(int)(10*factor));
        using var crop=img.GetRegion(new Rect2I((sz.X-w)/2,(sz.Y-h)/2,w,h));
        if(w>2560)crop.Resize(2560,1600,Image.Interpolation.Lanczos);
        if(import){
            var target=gallery+"/table-"+DateTime.UtcNow.Ticks+".png";
            if(DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(gallery))!=Error.Ok||
                crop.SavePng(target)!=Error.Ok){feedback="Could not save the image.";return;}
            imports.Add(target);photoIndex=imports.Count-1;
        }
        photo?.Dispose();
        photo=ImageTexture.CreateFromImage(crop);usePhoto=true;
        if(import){feedback="Picture saved on this computer.";Save();}
    }
    void Tabs(){
        for(int j=0;j<2;j++){
            bool brush=j==1,active=brush==design;
            V p=design?new(1138,204+86*j):new(1058,(mode==Mode.Menu?274:241)+86*j);
            var hit=R(p,94,74);
            string bg=active?gold:hit.HasPoint(mouse)?"32616a":deep;
            string fg=active?deep:paper;
            Box(p+V.Left*10,114,74,bg,18,gold);
            actions.Add((hit,()=>{design=brush;feedback="";}));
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
        if(usePhoto||table>=4)Surface(new Rect2(545,219,350,218),true);
        Card(new V(672,328),-1);Card(new V(771,328),36);
        Button("Deck     <   "+decks[deck]+"   >",new V(720,506),410,()=>{deck=(deck+1)%decks.Length;Save();});
        string label=usePhoto?"Custom "+(photoIndex+1):tables[table];
        Button("Table     <   "+label+"   >",new V(686,571),342,NextTable);
        V p=new(899,571);
        Button("",p,52,()=>picker.PopupCenteredRatio(.76f));
        Line(p+V.Left*11,p+V.Right*11,ink,4);
        Line(p+V.Up*11,p+V.Down*11,ink,4);
        Text(feedback==""?"Select + to add a PNG, JPEG or WebP.":feedback,new V(720,623),17,soft);
        Button("Reset custom",new V(720,674),330,ResetCustom,false,imports.Count>0,44);
        Button("Back to Settings",new V(720,741),330,()=>design=false,true);
    }
}
