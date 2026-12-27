using UnityEngine;

public static class DetourMenuView
{
    static Texture2D art;
    static readonly Color paper=new Color32(240,234,219,255), red=new Color32(246,91,72,255), muted=new Color32(182,186,188,255);
    static float u,x,y;
    static Color old,content,bg;
    static bool enabled;
    static int depth;
    static GUIStyle label;
    static Rect R(float dx,float dy,float w,float h)=>new Rect(x+dx*u,y+dy*u,w*u,h*u);
    static void Fill(Rect rect,Color c){
        GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    public static void Text(string txt,float top,int size,Color c,bool bold=false,float left=0){
        if(label==null)label=new GUIStyle(GUI.skin.label){padding=new RectOffset(0,0,0,0),alignment=TextAnchor.MiddleLeft,wordWrap=false};
        label.fontSize=Mathf.Max(10,Mathf.RoundToInt(size*u));
        label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        label.normal.textColor=c;
        GUI.Label(R(left,top,820,size*1.36f),txt,label);
    }
    public static void Begin(bool pause,string title){
        old=GUI.color;content=GUI.contentColor;bg=GUI.backgroundColor;enabled=GUI.enabled;depth=GUI.depth;
        GUI.depth=-200;GUI.color=GUI.contentColor=GUI.backgroundColor=Color.white;GUI.enabled=true;
        float w=Screen.width,h=Screen.height;
        u=Mathf.Min(w/1060f,h/900f);x=w*.085f;y=(h-900*u)*.5f;
        Rect screen=new Rect(0,0,w,h);
        if(!pause){
            if(!art)art=Resources.Load<Texture2D>("DetourNight");
            if(art)GUI.DrawTexture(screen,art,ScaleMode.ScaleAndCrop);
            else Fill(screen,new Color(.025f,.035f,.055f));
        }
        Fill(screen,new Color(.008f,.012f,.021f,pause? .59f:.09f));
        for(int i=0;i<80;i++)
            Fill(new Rect(i*w/120f,0,w/120f+0.1f,h),new Color(.012f,.017f,.026f,(pause? .65f:.44f)*(1-Mathf.SmoothStep(0,1,i/79f))));
        Fill(R(0,148,48,3),red);
        Text(pause?"THE LAST DETOUR":"14.10.2024     /     21.35",136,19,muted,true,65);
        if(title==null){
            Text("THE LAST",183,64,paper,true);
            Text("DETOUR",245,99,red,true);
        }else Text(title,222,pause?54:65,paper,true);
    }
    public static void End(){
        GUI.depth=depth;GUI.enabled=enabled;GUI.color=old;GUI.backgroundColor=bg;GUI.contentColor=content;
    }
    public static bool Button(string title,int row,bool available=true){
        float top=427+row*74;
        Rect area=R(0,top,435,65);
        bool hover=available&&area.Contains(Event.current.mousePosition);
        Fill(area,new Color(0,0,0,hover? .55f:.25f));
        Fill(R(0,top+64,435,1),new Color(1,1,1,.18f));
        if(hover)Fill(R(0,top+5,4,55),red);
        Text(title,top+14,26,available?(hover?red:paper):new Color(.49f,.49f,.49f),hover,hover?32:17);
        GUI.enabled=available;
        bool clicked=GUI.Button(area,GUIContent.none,GUIStyle.none);
        GUI.enabled=true;
        if(clicked) DetourSoundBus.Click();
        return clicked;
    }
    public static void Note(string t)=>Text(t,340,23,muted);
    public static float Slider(int i,string caption,float v,float min,float max){
        float top=390+i*105;
        Text(caption,top,23,paper);
        return GUI.HorizontalSlider(R(0,top+44,433,36),v,min,max);
    }
}
