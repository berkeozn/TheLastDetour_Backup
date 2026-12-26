using UnityEngine;
using UnityEngine.InputSystem;

public class ReadableNote : MonoBehaviour, IInteractable
{
    [Header("Note Settings")]
    [SerializeField] private string noteTitle;

    [TextArea(5, 20)]
    [SerializeField] private string noteContent;

    [Header("References")]
    [SerializeField] private PlayerInteraction playerInteraction;

    [Header("Current State")]
    [SerializeField] private bool hasBeenRead;

    private PlayerMovement movement;
    private PlayerLook look;
    private PlayerCrouch crouch;

    private bool isReading;
    private bool restoreInteraction;
    private int openedFrame;

    private bool movementEnabled;
    private bool lookEnabled;
    private bool crouchEnabled;
    private bool interactionEnabled;

    public bool HasBeenRead => hasBeenRead;

    private void Awake()
    {
        if (playerInteraction == null)
        {
            Debug.LogError("Player Interaction atanmamış!", this);
            return;
        }

        movement = playerInteraction.GetComponent<PlayerMovement>();
        look = playerInteraction.GetComponent<PlayerLook>();
        crouch = playerInteraction.GetComponent<PlayerCrouch>();
    }

    public string GetInteractionText()
    {
        return "[F] " + noteTitle + " oku";
    }

    public void Interact()
    {
        if (isReading || restoreInteraction)
            return;

        if (playerInteraction == null ||
            movement == null ||
            look == null)
        {
            Debug.LogError("Belge referansları eksik!", this);
            return;
        }

        isReading = true;
        hasBeenRead = true;
        openedFrame = Time.frameCount;

        movementEnabled = movement.enabled;
        lookEnabled = look.enabled;
        interactionEnabled = playerInteraction.enabled;

        movement.enabled = false;
        look.enabled = false;
        playerInteraction.enabled = false;

        if (crouch != null)
        {
            crouchEnabled = crouch.enabled;
            crouch.enabled = false;
        }

        Debug.Log(noteTitle + " okundu.");
    }

    private void Update()
    {
        if (!isReading || Time.frameCount == openedFrame)
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.fKey.wasPressedThisFrame ||
            keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseNote();
        }
    }

    private void CloseNote()
    {
        isReading = false;

        if (movement != null)
            movement.enabled = movementEnabled;

        if (look != null)
            look.enabled = lookEnabled;

        if (crouch != null)
            crouch.enabled = crouchEnabled;

        restoreInteraction = true;
    }

    private void LateUpdate()
    {
        if (!restoreInteraction)
            return;

        if (playerInteraction != null)
            playerInteraction.enabled = interactionEnabled;

        restoreInteraction = false;
    }

    private void OnDisable()
    {
        if (isReading)
            CloseNote();

        if (restoreInteraction && playerInteraction != null)
            playerInteraction.enabled = interactionEnabled;

        restoreInteraction = false;
    }

    private Vector2 detourScroll;
    private int detourLastOpen = -1;

    private void OnGUI()
    {
        if (!isReading) return;
        if (openedFrame != detourLastOpen)
        {
            detourLastOpen = openedFrame;
            detourScroll = Vector2.zero;
        }
        var previousColor = GUI.color;
        var previousMatrix = GUI.matrix;
        int previousDepth = GUI.depth;
        try
        {
            GUI.matrix = Matrix4x4.identity;
            GUI.depth = -100;
            float w = Screen.width, h = Screen.height;
            if (w < 1 || h < 1) return;
            float unit = Mathf.Min(h / 900f, w / 650f);
            float pageW = Mathf.Min(w * .86f, 610 * unit);
            float pageH = Mathf.Min(h * .80f, 790 * unit);
            float x = (w - pageW) * .5f, y = (h - pageH) * .46f;
            float margin = pageW * .077f;
            float inner = pageW - 2 * margin;
            Color ink = new Color(.16f,.115f,.08f);
            Color accent = new Color(.47f,.20f,.12f);
            void Fill(Rect r, Color c)
            {
                GUI.color = c;
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            GUIStyle Type(float size, Color color, TextAnchor anchor, bool bold)
            {
                var style = new GUIStyle(GUI.skin.label);
                style.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * unit));
                style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                style.alignment = anchor;
                style.padding = new RectOffset();
                style.wordWrap = true;
                style.richText = false;
                style.normal.textColor = color;
                style.hover.textColor = color;
                return style;
            }
            Fill(new Rect(0,0,w,h),new Color(.015f,.012f,.01f,.84f));
            Fill(new Rect(x+6*unit,y+8*unit,pageW,pageH),new Color(0,0,0,.38f));
            Fill(new Rect(x,y,pageW,pageH),new Color(.91f,.86f,.735f));
            Fill(new Rect(x,y,pageW,5*unit),accent);
            var title = Type(28,accent,TextAnchor.MiddleCenter,true);
            var heading = new GUIContent(noteTitle ?? "");
            while(title.fontSize > 1 && title.CalcHeight(heading,inner)>pageH*.103f) title.fontSize--;
            GUI.Label(new Rect(x+margin,y+pageH*.014f,inner,pageH*.105f),heading,title);
            Fill(new Rect(x+margin,y+.125f*pageH,inner,Mathf.Max(1,unit)),accent);
            Rect area = new Rect(x+margin,y+.16f*pageH,inner,pageH*.79f);
            var body = Type(21,ink,TextAnchor.UpperLeft,false);
            var content = new GUIContent(noteContent ?? "");
            int floor = Mathf.Max(1,Mathf.RoundToInt(unit*16));
            while(body.fontSize>floor && body.CalcHeight(content,area.width)+3 > area.height) body.fontSize--;
            bool scroll = body.CalcHeight(content,area.width)+3 > area.height;
            if (scroll)
            {
                float bw = Mathf.Max(1,area.width - GUI.skin.verticalScrollbar.fixedWidth - 10);
                Rect bounds = new Rect(0,0,bw,body.CalcHeight(content,bw)+6);
                detourScroll = GUI.BeginScrollView(area,detourScroll,bounds,false,true);
                try { GUI.Label(bounds,content,body); } finally { GUI.EndScrollView(); }
            }
            else GUI.Label(area,content,body);
            GUI.Label(new Rect(0,y+pageH+.009f*h,w,.068f*h),
                scroll ? "Fare tekerleği ile kaydır    •    [F] / [ESC] Kapat" : "[F] / [ESC] Kapat",
                Type(18,Color.white,TextAnchor.MiddleCenter,true));
        }
        finally
        {
            GUI.depth = previousDepth;
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }
    }
    public void LoadNote(bool read)
{
    hasBeenRead = read;
}
}