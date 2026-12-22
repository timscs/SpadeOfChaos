using Godot;
internal static class DisplayModes {
    public static readonly Vector2I[] Sizes={
        new(3840,2160),new(2560,1440),new(1920,1080),new(1280,720),new(800,600)
    };
    public static bool Fits(Vector2I size){
        var desktop=DisplayServer.ScreenGetSize(DisplayServer.WindowGetCurrentScreen());
        return size.X<=desktop.X && size.Y<=desktop.Y;
    }
}
