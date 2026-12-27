using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerInteraction interaction;

    private bool showInventory;

    private void Awake()
    {
        if (inventory == null ||
            playerHealth == null ||
            interaction == null)
        {
            Debug.LogError("InventoryUI referansları eksik!");
            enabled = false;
        }
    }

    private void Update()
    {
        if (Keyboard.current == null ||
            playerHealth.IsDead ||
            !interaction.enabled ||
            Time.timeScale == 0f)
        {
            showInventory = false;
            return;
        }

        showInventory = Keyboard.current.tabKey.isPressed;
    }

    private void OnGUI()
    {
        if (!showInventory || Event.current.type != EventType.Repaint) return;
        if (memoryArt == null)
        {
            memoryArt = new Texture2D[] {
                Resources.Load<Texture2D>("DTMemoryBear"),
                Resources.Load<Texture2D>("DTMemoryRing"),
                Resources.Load<Texture2D>("DTMemoryKey")
            };
            memoryLabel = new GUIStyle(GUI.skin.label) {
                padding = new RectOffset(), wordWrap = false, richText = false
            };
        }
        Color old = GUI.color, content = GUI.contentColor;
        bool wasEnabled = GUI.enabled;
        Matrix4x4 prior = GUI.matrix;
        try
        {
            GUI.enabled = true;
            GUI.contentColor = Color.white;
            float w = Screen.width, h = Screen.height;
            float s = Mathf.Min(w / 1360f, h / 940f);
            GUI.matrix = Matrix4x4.identity;
            Paint(0,0,w,h,new Color(.012f,.018f,.028f,.43f));
            GUI.matrix = Matrix4x4.TRS(new Vector3((w-1080*s)/2,(h-530*s)/2,0),
                Quaternion.identity, new Vector3(s,s,1));
            Paint(0,0,1080,530,new Color(.035f,.042f,.057f,.965f));
            Paint(44,45,5,38,accent);
            Caption("HATIRALAR",65,35,600,56,37,ivory,TextAnchor.MiddleLeft,true);
            int total = (inventory.HasTeddyBear?1:0)+(inventory.HasWeddingRing?1:0)+(inventory.HasCarKey?1:0);
            Caption(total+" / 3",830,35,206,56,28,total==3?gold:ivory,TextAnchor.MiddleRight,true);
            for(int i=0;i<3;i++)
                Paint(44+334*i,110,324,3,i<total?gold:edge);
            Card(0,"Oyuncak Ayı",inventory.HasTeddyBear);
            Card(1,"Alyans",inventory.HasWeddingRing);
            Card(2,"Araba Anahtarı",inventory.HasCarKey);
            Caption("THE LAST DETOUR",44,461,500,40,17,muted,TextAnchor.MiddleLeft,true);
            Caption("Kapatmak için TAB tuşunu bırak",500,461,536,40,18,muted,TextAnchor.MiddleRight,false);
        }
        finally
        {
            GUI.matrix=prior; GUI.color=old; GUI.contentColor=content; GUI.enabled=wasEnabled;
        }
    }

    private Texture2D[] memoryArt;
    private GUIStyle memoryLabel;
    private static readonly Color gold=new Color32(232,186,109,255),
        accent=new Color32(246,91,72,255), ivory=new Color32(240,234,219,255),
        muted=new Color32(176,180,186,255), edge=new Color32(61,64,70,255);

    private static void Paint(float x,float y,float w,float h,Color c)
    {
        GUI.color=c;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
    }
    private void Caption(string text,float x,float y,float w,float h,int size,Color c,TextAnchor align,bool bold)
    {
        GUI.color=Color.white;
        memoryLabel.alignment=align;
        memoryLabel.fontSize=size;
        memoryLabel.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        memoryLabel.normal.textColor=c;
        GUI.Label(new Rect(x,y,w,h),text,memoryLabel);
    }
    private void Card(int i,string title,bool found)
    {
        int x=44+i*338;
        Paint(x,144,316,299,found?gold:edge);
        Paint(x+2,146,312,295,found?new Color32(36,31,29,255):new Color32(39,43,51,255));
        Caption("0"+(i+1),x+16,151,50,36,16,found?gold:muted,TextAnchor.MiddleLeft,false);
        if(memoryArt[i])
        {
            GUI.color=found?Color.white:new Color(0,0,0,.79f);
            GUI.DrawTexture(new Rect(x+58,167,200,200),memoryArt[i],ScaleMode.ScaleToFit,true);
        }
        Paint(x+32,376,252,1,found?new Color32(99,79,54,255):edge);
        Caption(found?title:"???",x+5,380,306,55,25,found?ivory:muted,TextAnchor.MiddleCenter,true);
    }
}