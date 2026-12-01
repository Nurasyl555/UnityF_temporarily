using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using SunfallHaven.Core;
using SunfallHaven.Inventory;
using SunfallHaven.Interaction;
using SunfallHaven.Saving;

namespace SunfallHaven.UI
{
    public sealed class SunfallInterface : MonoBehaviour
    {
        static readonly Color Ink = new Color32(49,33,22,255);
        static readonly Color Ivory = new Color32(255,244,211,255);
        static readonly Color Pine = new Color32(21,58,53,245);
        static readonly Color Gold = new Color32(251,196,92,255);
        RectTransform screen;
        [SerializeField] RectTransform title, book, pause, victory, hud;
        [SerializeField] Text levelName;
        [SerializeField] Button startButton, helpButton, backButton, resumeButton, restartButton, pauseMenuButton, replayButton, winMenuButton;
        GameFlowManager flow;
        PlayerInventory bag;
        PlayerInteraction interaction;
        [SerializeField] RawImage machete;
        [SerializeField] Text inventoryText;
        bool isMenu;
        Font font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        static void Install(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive) return;
            switch (scene.name)
            {
                case "MainMenu": case "Beach": case "Jungle_Work": case "Lighthouse":
                    if (FindFirstObjectByType<SunfallInterface>()) break;
                    var layout = Resources.Load<SunfallInterface>("SunfallLayout");
                    if (layout) Instantiate(layout);
                    break;
            }
        }

        void Start()
        {
            if (!FindFirstObjectByType<EventSystem>())
                new GameObject("Interface Input", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(transform);

            string level = SceneManager.GetActiveScene().name;
            isMenu = level == "MainMenu";
            ShowPage(isMenu ? "Main menu" : "HUD");
            if (isMenu)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                startButton.onClick.AddListener(NewGame);
                helpButton.onClick.AddListener(() => book.gameObject.SetActive(true));
                backButton.onClick.AddListener(() => book.gameObject.SetActive(false));
                return;
            }
            flow = FindFirstObjectByType<GameFlowManager>();
            if (!flow) flow = gameObject.AddComponent<GameFlowManager>();
            bag = FindFirstObjectByType<PlayerInventory>();
            interaction = FindFirstObjectByType<PlayerInteraction>();
            levelName.text = level == "Jungle_Work" ? "Jungle" : level;
            resumeButton.onClick.AddListener(flow.ResumeGame);
            restartButton.onClick.AddListener(flow.RestartLevel);
            pauseMenuButton.onClick.AddListener(Menu);
            replayButton.onClick.AddListener(NewGame);
            winMenuButton.onClick.AddListener(Menu);
            flow.BindInterface(pause.gameObject,victory.gameObject);
            flow.OnPauseChanged += PauseChanged;
            flow.OnVictory += Won;
        }

        void CreateCanvas()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas = new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 100;
            var scale = canvas.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1440,810);
            scale.matchWidthOrHeight = .55f;
            screen = (RectTransform)canvas.transform;
        }

        void BuildLevelPanels(string level)
        {
            hud = Layer("HUD");
            var badge = Box(hud,"Location",.026f,.86f,.36f,.966f,Pine);
            Label(badge,"SUNFALL HAVEN",.06f,.54f,.96f,.94f,15,Gold);
            levelName = Label(badge,level=="Jungle_Work"?"Jungle":level,.06f,.04f,.96f,.57f,28,Ivory);
            var slot = Box(hud,"Equipment",.75f,.875f,.975f,.966f,Pine);
            machete = Picture(slot,"Machete",.03f,.1f,.29f,.9f,true);
            inventoryText = Label(slot,"",.30f,.05f,.99f,.95f,20,Ivory);
            pause = Layer("Pause");
            Shade(pause);
            var frame = Picture(pause,"Frame",.24f,.12f,.76f,.88f,false).rectTransform;
            Label(frame,"Paused",.13f,.64f,.87f,.85f,48,Ink,true);
            resumeButton = ButtonAt(frame,"Resume",.28f,.49f,.72f,.61f);
            restartButton = ButtonAt(frame,"Restart level",.28f,.34f,.72f,.46f);
            pauseMenuButton = ButtonAt(frame,"Main menu",.28f,.19f,.72f,.31f);
            victory = BuildCover(true);
        }

        public void ShowPage(string page)
        {
            title.gameObject.SetActive(page == "Main menu" || page == "How to play");
            book.gameObject.SetActive(page == "How to play");
            hud.gameObject.SetActive(page == "HUD");
            pause.gameObject.SetActive(page == "Pause");
            victory.gameObject.SetActive(page == "Victory");
        }

#if UNITY_EDITOR
        public void CreateEditableLayout()
        {
            CreateCanvas();
            title = BuildCover(false);
            BuildLevelPanels("Beach");
            inventoryText.text = "Machete equipped";
            ShowPage("Main menu");
        }
#endif

        RectTransform BuildCover(bool won)
        {
            var page = Layer(won?"Victory":"Title");
            Picture(page,won?"Treasure":"Island",0,0,1,1,false,true);
            var card = Box(page,"Menu",won?.55f:.055f,.17f,won?.95f:.455f,.81f,new Color32(16,42,42,238));
            Label(card,won?"LIGHTHOUSE":"ISLAND ADVENTURE",.10f,.78f,.94f,.90f,18,Gold);
            Label(card,won?"Treasure found!":"Sunfall Haven",.10f,.54f,.94f,.78f,54,Ivory);
            Label(card,won?"The island’s treasure is yours.":"Follow the island trail to the lighthouse.",.10f,.43f,.94f,.56f,21,Ivory);
            var primary = ButtonAt(card,won?"Play again":"Start adventure",.10f,.24f,.90f,.38f);
            if (won) replayButton = primary; else startButton = primary;
            if (won) winMenuButton = ButtonAt(card,"Main menu",.10f,.07f,.90f,.20f);
            else
            {
                helpButton = ButtonAt(card,"How to play",.10f,.07f,.90f,.20f);
                book = Layer("How to play");
                Shade(book);
                var frame = Picture(book,"Frame",.20f,.10f,.80f,.90f,false).rectTransform;
                Label(frame,"How to play",.13f,.62f,.87f,.83f,44,Ink,true);
                Label(frame,"WASD   Move       Shift   Sprint\nSpace   Jump       E   Interact\nMouse   Look       Esc   Pause",.15f,.32f,.85f,.63f,25,Ink,true);
                backButton = ButtonAt(frame,"Back",.32f,.15f,.68f,.28f);
                book.gameObject.SetActive(false);
            }
            return page;
        }

        void Update()
        {
            if (!inventoryText || !hud.gameObject.activeSelf) return;
            bool equipped = bag && bag.HasItem("Machete");
            machete.enabled = equipped;
            inventoryText.text = equipped ? "Machete equipped" : "No machete";
        }

        void PauseChanged(bool paused)
        {
            hud.gameObject.SetActive(!paused);
            if (interaction) interaction.enabled = !paused;
        }
        void Won() => PauseChanged(true);
        void OnDestroy()
        {
            if (!flow) return;
            flow.OnPauseChanged -= PauseChanged;
            flow.OnVictory -= Won;
        }
        static void NewGame() { GameSaveSystem.ClearAllSaves(); Load("Beach"); }
        static void Menu() => Load("MainMenu");
        static void Load(string scene) { Time.timeScale=1; SceneManager.LoadScene(scene); }

        RectTransform Layer(string name) => Rect(screen,name,0,0,1,1);
        static RectTransform Rect(RectTransform parent,string name,float x,float y,float right,float top)
        {
            var r = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin=new Vector2(x,y); r.anchorMax=new Vector2(right,top);
            r.offsetMin=Vector2.zero; r.offsetMax=Vector2.zero;
            return r;
        }
        static RectTransform Box(RectTransform parent,string name,float x,float y,float right,float top,Color color)
        {
            var r=Rect(parent,name,x,y,right,top);
            r.gameObject.AddComponent<Image>().color=color;
            return r;
        }
        static void Shade(RectTransform page) => Box(page,"Shade",0,0,1,1,new Color32(11,30,31,185));
        static RawImage Picture(RectTransform parent,string name,float x,float y,float right,float top,bool fit,bool cover=false)
        {
            var slot=Rect(parent,name,x,y,right,top);
            var view=Rect(slot,"Artwork",0,0,1,1);
            var image=view.gameObject.AddComponent<RawImage>();
            var artwork = SunfallArtwork.Current;
            if (!artwork) artwork = Resources.Load<SunfallArtwork>("SunfallArtwork");
            image.texture = artwork ? artwork.Get(name) : Resources.Load<Texture2D>("SunfallUI/"+name);
            image.raycastTarget=false;
            if ((fit||cover) && image.texture)
            {
                var aspect=view.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode=cover?AspectRatioFitter.AspectMode.EnvelopeParent:AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio=(float)image.texture.width/image.texture.height;
            }
            return image;
        }
        Text Label(RectTransform parent,string value,float x,float y,float right,float top,int size,Color color,bool center=false)
        {
            var label=Rect(parent,"Label",x,y,right,top).gameObject.AddComponent<Text>();
            label.font=font; label.text=value; label.fontSize=size; label.color=color;
            label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            label.resizeTextForBestFit=true; label.resizeTextMinSize=12; label.resizeTextMaxSize=size;
            label.raycastTarget=false;
            return label;
        }
        Button ButtonAt(RectTransform parent,string caption,float x,float y,float right,float top)
        {
            var r=Box(parent,caption,x,y,right,top,Gold);
            var button=r.gameObject.AddComponent<Button>();
            button.targetGraphic=r.GetComponent<Image>();
            
            Label(r,caption,.04f,.05f,.96f,.95f,24,Ink,true);
            return button;
        }
    }
}
