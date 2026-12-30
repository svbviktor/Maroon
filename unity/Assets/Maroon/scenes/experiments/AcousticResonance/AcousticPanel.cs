using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;
using GEAR.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Maroon.Experiments.AcousticResonance
{
    public sealed class AcousticPanel : MonoBehaviour
    {
        public Canvas Surface { get; private set; }
        public AcousticSession Session => bench.Session;
        AcousticModel Model => Session.Settings;
        public static readonly Color Mint = new Color32(98,237,204,255);
        public static readonly Color Gold = new Color32(255,199,97,255);
        static readonly Color Paper = new Color32(235,245,251,255);
        static readonly Color Ink = new Color32(11,26,38,255);
        static readonly Color Slate = new Color32(23,46,63,255);
        static readonly Color Key = new Color32(42,72,93,255);
        AcousticBench bench;
        LanguageManager languages;
        readonly Dictionary<string,string[]> words = new Dictionary<string,string[]>();
        readonly List<Action> update = new List<Action>();
        Font font;
        RectTransform root, setup, run, book;
        InputField one, two;
        SpectrumPlot plot;
        int language, step, page, answer;
        bool reading, error, captured;
        int editing, cursorBeforeEdit, invalid;
        string notice;
        Action pending;
        RectTransform confirm, empty, rows, editBar, markBar;
        Image leftBase, rightBase;
        Text hoverLabel;
        Transform hovered;
        public bool Enlarged { get; private set; }
        public bool ObjectsEnabled => step >= 8 && !reading && pending == null;
        bool Draft => !Session.Saved && Session.MarkedHz(1).HasValue;
        bool Editing => editing != 0;
        bool Completed => answer == 1;
        string L(string key) => words[key][language];
        string F(double value, int decimals = 2) => value.ToString("F" + decimals,
            CultureInfo.GetCultureInfo(language == 1 ? "de-DE" : language == 2 ? "uk-UA" : "en-US"));
        string Hz => L("Hz");
        string Tube(AcousticModel m) => L(m.Capped ? "Closed" : "Open");
        string Source(AcousticModel m) => L(m.Speaker ? "Speaker" : "Phone");
        string Forecast(double? hz) => hz.HasValue ? F(hz.Value, 0) : "—";

        static RectTransform Rect(Transform parent, string id, float x, float y, float w, float h)
        {
            var r = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
            r.anchoredPosition = new Vector2(x,-y);
            r.sizeDelta = new Vector2(w,h);
            return r;
        }

        static Image Box(Transform parent, string id, int x, int y, int w, int h, Color color)
        {
            var image = Rect(parent,id,x,y,w,h).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        Text Label(Transform parent, string id, int x, int y, int w, int h, int size, Func<string> value,
            Color? color = null, bool bold = false, bool center = false)
        {
            var label = Rect(parent,id,x,y,w,h).gameObject.AddComponent<Text>();
            label.raycastTarget = false;
            label.font = font;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.fontSize = size;
            label.color = color ?? Paper;
            label.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = size;
            if (value != null) update.Add(()=> label.text = value());
            return label;
        }

        Button ButtonAt(Transform parent, string id, int x, int y, int w, Func<string> text,
            Action action, Func<bool> enabled = null, Func<bool> accent = null)
        {
            var bg = Box(parent,id,x,y,w,46,Key);
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            var border = bg.gameObject.AddComponent<Outline>();
            border.effectDistance = new Vector2(1.5f,-1.5f);
            border.effectColor = Gold;
            var caption = Label(bg.transform,id+"Text",5,1,w-10,44,21,text,Paper,true,true);
            update.Add(()=>{
                button.interactable = enabled == null || enabled();
                bool lit = accent != null && accent();
                border.enabled = button.interactable && NextAction(id);
                bg.color = lit ? Mint : Key;
                caption.color = lit ? Ink : button.interactable ? Paper : new Color(.57f,.66f,.71f);
            });
            button.onClick.AddListener(()=>{
                error = false;
                action();
                bench.Refresh();
            });
            return button;
        }

        InputField InputBox(int x, string id)
        {
            var box = Box(run,id,x,403,260,46,Ink);
            var field = box.gameObject.AddComponent<InputField>();
            field.targetGraphic = box;
            field.textComponent = Label(box.transform,id+"Value",10,0,220,46,25,null,Gold,true,true);
            field.placeholder = Label(box.transform,id+"Hint",10,0,220,46,21,()=>L(id=="f₁"?"Peak1":"Peak2")+"  /  "+Hz,null,false,true);
            field.contentType = InputField.ContentType.IntegerNumber;
            field.characterLimit = 4;
            update.Add(()=>field.interactable = !Session.Recording && !Session.Frozen && !Session.FreeMode);
            return field;
        }

        public void Setup(AcousticBench owner)
        {
            bench = owner;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var xml = new XmlDocument();
            xml.LoadXml(Resources.Load<TextAsset>("MLG/acousticresonance").text);
            foreach (XmlElement node in xml.SelectNodes("//Translation"))
                words.Add(node.GetAttribute("Key").Substring(3), new[] {
                    node["English"].InnerText, node["German"].InnerText, node["Ukrainian"].InnerText });
            Surface = new GameObject("Acoustic instrument",typeof(RectTransform)).AddComponent<Canvas>();
            Surface.renderMode = RenderMode.ScreenSpaceOverlay;
            Surface.sortingOrder = 20;
            var scaler = Surface.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Surface.gameObject.AddComponent<GraphicRaycaster>();
            root = Rect(Surface.transform,"Instrument",0,0,1600,900);
            root.anchorMin = root.anchorMax = root.pivot = Vector2.one * .5f;

            Box(root,"Header",0,0,1600,87,Ink);
            Label(root,"Title",32,10,655,62,34,()=>L("Title"),Paper,true);
            var badge = Box(root,"Completion",32,15,655,56,Mint);
            Label(badge.transform,"CompletionTitle",12,0,631,56,28,()=>L("Complete"),Ink,true,true);
            update.Add(()=>badge.gameObject.SetActive(Completed));
            ButtonAt(root,"Inspect",704,20,196,()=>L(Enlarged?"ExpandBack":"Inspect"),
                ()=>Enlarged=!Enlarged,()=>!reading && pending==null,()=>Enlarged);
            for (int i=0;i<3;i++)
            {
                int n=i;
                string tag = new[]{"EN","DE","UK"}[i];
                ButtonAt(root,tag,914+i*72,20,64,()=>tag,()=>ChangeLanguage(n),null,()=>language==n);
            }
            ButtonAt(root,"Book",1140,20,220,()=> reading?L("Back"):Session.Recording?L("Busy"):
                L("Logbook")+"  ("+Session.Journal.Count/2+")", ToggleJournal,
                ()=>!Session.Recording && pending==null,()=>reading);
            ButtonAt(root,"Restart",1372,20,196,()=>L("Reset"),Restart);

            leftBase = Box(root,"Spectrum base",0,394,990,506,Ink);
            rightBase = Box(root,"Control base",990,87,610,813,Slate);
            run = Rect(root,"Measure",0,0,1600,900);
            BuildControls();
            BuildPlot();
            BuildSetup();
            BuildJournal();
            BuildConfirm();
            hoverLabel = Label(root,"Action",24,95,490,40,22,HoverText,Ink,true,true);
            var chip = Box(root,"Hover plate",24,95,490,40,Mint);
            chip.raycastTarget = false;
            chip.transform.SetAsFirstSibling();
            update.Add(()=>chip.gameObject.SetActive(hoverLabel.text.Length>0));
            languages = LanguageManager.Instance;
            if (languages)
            {
                languages.OnLanguageChanged.AddListener(Sync);
                Sync(languages.CurrentLanguage);
            }
        }

        void Sync(SystemLanguage lang)
        {
            language = lang == SystemLanguage.German ? 1 : lang == SystemLanguage.Ukrainian ? 2 : 0;
            Refresh();
        }

        void ChangeLanguage(int n)
        {
            language = n;
            if (languages) languages.SetLanguage(new[]{"English","German","Ukrainian"}[n]);
        }

        void OnDestroy()
        {
            if (languages) languages.OnLanguageChanged.RemoveListener(Sync);
            if (Surface) Destroy(Surface.gameObject);
        }

        public void Restart()
        {
            Session.Restart();
            step = page = answer = editing = invalid = 0;
            notice = null;
            hovered = null;
            pending = null;
            Enlarged = captured = false;
            error = reading = false;
            one.text = two.text = "";
            ResetPlot();
        }

        void BuildSetup()
        {
            setup = Rect(root,"Setup",0,0,1600,900);
            Label(setup,"Heading",1024,110,540,65,28,()=>L("Setup"),Mint,true);
            Label(setup,"Chain",1024,190,542,115,24,()=>L("Goal")+"\n"+L("Chain"));
            string[] ids = {"Noise","Tube","Mic","Analyzer"};
            for (int i=0;i<4;i++)
            {
                int n = i;
                int slot = (i+2)%4;
                ButtonAt(setup,ids[i],1024+slot%2*276,330+slot/2*60,260,
                    ()=>(step>n?(n+1)+"   ":"")+L(ids[n]),()=>{
                        if (step==n) step++;
                        else error=true;
                    },()=>step<=n,()=>step>n);
            }
            ButtonAt(setup,"Log",1024,466,540,()=>L("Log"),()=>step++,()=>step==4,()=>step>4);
            Label(setup,"Check",1024,530,540,78,23,()=>error?L("Retry"):L("Step"+Mathf.Min(7,step)),Gold);
            ButtonAt(setup,"CheckOn",1024,620,165,()=>L("On"),()=>{Session.SetNoise(true);step=6;},()=>step>=5,()=>Session.NoiseOn);
            ButtonAt(setup,"CheckOff",1203,620,165,()=>L("Off"),()=>{Session.SetNoise(false);step=7;},()=>step==6);
            ButtonAt(setup,"Next",1382,620,182,()=>L("Next"),()=>step=8,()=>step==7,()=>step==7);
            ButtonAt(setup,"Free",1024,803,540,()=>L("Free"),()=>{ Session.Restart(true); step=8; });
            Label(setup,"Intro",44,425,910,145,26,()=>L("Intro"));
            Label(setup,"Path",44,586,905,95,28,()=>{
                var path = new List<string>();
                for (int i=0;i<4;i++) path.Add(i<step?L(ids[i]):" … ");
                return string.Join("   →   ",path);
            },Mint,true);
            Label(setup,"Equations",44,706,910,126,25,()=> L("SpeedHint")+"\n"+
                "fₙ = nc / (2L + "+F(1.2,1)+"d)     ·     n = 1, 2, …\n"+
                "fₙ = nc / (4L + "+F(1.2,1)+"d)     ·     n = 1, 3, …",Gold);
        }

        void BuildControls()
        {
            Label(run,"Column",1024,99,540,52,27,()=>L("TubeHead")+"    /    "+Tube(Model),Mint,true);
            for (int n=0;n<2;n++)
            {
                bool length=n==0;
                int x=1024+276*n;
                foreach (int delta in new[]{-1,1})
                    ButtonAt(run,(length?"Length":"Temp")+delta,x+(delta<0?0:206),166,56,()=>delta<0?"−":"+",
                        ()=>Configure(length?delta:0,length?0:delta,false,false),
                        ()=>!Session.Recording && (length ? (delta<0?Model.LengthCm>15:Model.LengthCm<25)
                                                         : (delta<0?Model.TemperatureC>0:Model.TemperatureC<30)));
                Label(run,"Scale"+n,x+58,166,146,46,24,
                    ()=>length?"L "+Model.LengthCm+" "+L("Cm"):Model.TemperatureC+" °C",Paper,true,true);
            }
            Label(run,"Speed",1024,220,540,46,22,()=>"d = 8 "+L("Cm")+"      "+L("Speed")+"   "+F(Model.Speed,1)+" "+L("MS"));
            ButtonAt(run,"Cap",1024,280,260,()=>L(Model.Capped?"Remove":"Attach"),bench.ToggleCap,()=>!Session.Recording,()=>Model.Capped);
            ButtonAt(run,"Source",1300,280,264,()=>Source(Model),()=>Configure(0,0,false,true),()=>!Session.Recording,()=>Model.Speaker);
            Label(run,"Predict",1024,342,540,51,24,()=>L(Session.FreeMode?"Free":"Predict"),Mint,true);
            one=InputBox(1024,"f₁");
            two=InputBox(1300,"f₂");
            Label(run,"Record",1024,464,540,45,24,()=>L("Measure")+"    /    "+L(Session.Docked?"AtTube":"AtStand"),Mint,true);
            ButtonAt(run,"RecordToggle",1024,521,145,()=>L(Session.Recording?"Stop":Session.Frozen?"Repeat":"Start"),
                ()=>Guard(Record),null,()=>Session.Recording);
            ButtonAt(run,"Power",1180,521,158,()=>L(Session.NoiseOn?"NoiseLive":"Signal"),
                ()=>{Session.SetNoise(!Session.NoiseOn); captured |= Session.Live; notice=null;},null,()=>Session.NoiseOn);
            ButtonAt(run,"Dock",1349,521,215,()=>L(Session.Docked?"Undock":"Dock"),bench.TogglePhone,null,()=>Session.Docked);
            Label(run,"Phase",1024,580,540,36,19,()=>Completed && Session.Saved
                ? L("Complete") : L("GuideHead")+"   /   "+Phase()+"  /  6",Mint,true);
            Label(run,"Guide",1024,619,540,91,23,Guide,Gold,true);
            Label(run,"Comparison",1024,711,540,88,21,Comparison);
            markBar=Rect(run,"Marks",1024,818,540,46);
            ButtonAt(markBar,"First",0,0,168,()=>MarkTitle(1),()=>Mark(1),()=>Session.Frozen);
            ButtonAt(markBar,"Second",179,0,168,()=>MarkTitle(2),()=>Mark(2),
                ()=>Session.Frozen && Session.MarkedHz(1).HasValue);
            ButtonAt(markBar,"Save",358,0,182,()=>L("Save"),Save,()=>Session.ShowTheory,()=>Session.ShowTheory);
            editBar=Rect(run,"Editing",1024,818,540,46);
            ButtonAt(editBar,"Apply",0,0,260,()=>L("Apply")+"  "+plot.Cursor,()=>Place(editing),null,()=>true);
            ButtonAt(editBar,"Cancel",276,0,264,()=>L("Cancel"),()=>{
                plot.Select(cursorBeforeEdit); editing=0; invalid=0; notice=null;
            });
            var open = ButtonAt(run,"SavedBook",1024,818,540,()=>L(Session.HasCapPair && !Completed
                ? "Conclude" : "BookOpen"),ToggleJournal,null,()=>true);
            update.Add(()=>open.gameObject.SetActive(Session.Saved));
        }

        string MarkTitle(int mode)
        {
            var value=Session.MarkedHz(mode);
            return value.HasValue ? L("Edit")+" "+mode+" · "+value : L(mode==1?"First":"Second");
        }

        void Mark(int mode)
        {
            notice=null;
            invalid=0;
            var previous=Session.MarkedHz(mode);
            if (!previous.HasValue) { Place(mode); return; }
            editing=mode;
            cursorBeforeEdit=plot.Cursor;
            plot.Show(0);
            plot.Select(previous.Value);
            if (plot.Width!=4000) plot.Range(true);
        }

        void Place(int mode)
        {
            int? other=Session.MarkedHz(3-mode);
            if (other==plot.Cursor) { notice="Same"; return; }
            if (other.HasValue && (mode==1 ? plot.Cursor>other.Value : plot.Cursor<other.Value))
            { notice="Order"; return; }
            if (!Session.Mark(mode,plot.Cursor)) return;
            notice=null;
            editing=invalid=0;
            if (mode==1 && !other.HasValue) plot.Range(false);
        }

        void Save()
        {
            notice=null;
            invalid=Session.Save()?0:!Session.Correct(1)?1:2;
        }

        void ToggleJournal()
        {
            reading=!reading;
            Enlarged=false;
            page=Mathf.Max(0,Session.Journal.Count/2-1);
        }

        public void Hover(Transform part)
        {
            hovered=part;
            Refresh();
        }

        string HoverText()
        {
            if (!ObjectsEnabled || !hovered) return "";
            return hovered==bench.phone?L(Session.Docked?"Undock":"Dock"):
                Session.Recording?"":L(Model.Capped?"Remove":"Attach");
        }

        public void MovePhone()
        {
            if (!ObjectsEnabled) return;
            bool recording=Session.Recording;
            Session.SetDocked(!Session.Docked);
            captured |= Session.Live;
            notice=recording && !Session.Recording?"Lost":null;
            bench.Refresh();
        }

        int Phase() => Session.Saved?6:Session.Frozen?(Session.ShowTheory?5:4):
            Session.Recording || Session.FreeMode?3:2;

        static readonly string[] SetupPath = {"Noise","Tube","Mic","Analyzer","Log","CheckOn","CheckOff","Next"};

        bool NextAction(string id)
        {
            if (reading || pending!=null || Enlarged) return false;
            if (step<8) return id==SetupPath[step];
            if (Session.Saved) return !Completed && id==(Session.HasCapPair?"SavedBook":"Cap");
            if (Editing) return id=="Apply";
            if (invalid!=0) return id==(invalid==1?"First":"Second");
            if (Session.Frozen) return id==(!Draft?"First":!Session.ShowTheory?"Second":"Save");
            if (!Session.Recording || Session.Live) return id=="RecordToggle";
            return id==(Session.NoiseOn?"Dock":"Power");
        }

        string Guide()
        {
            if (notice!=null) return L(notice);
            if (Editing) return L("Move")+" "+editing;
            if (invalid!=0) return L("Incorrect")+" "+invalid;
            if (Session.Saved) return L(Completed?"AfterFinish":Session.HasCapPair?"Finish":
                Model.Capped?"Other":"Follow");
            if (Session.Frozen) return L(!Draft?"Mark1":!Session.ShowTheory?"Mark2":"Review");
            if (Session.Live) return L("Live");
            if (Session.Recording) return L(!Session.NoiseOn?(captured?"Paused":"NoiseStart"):"Waiting");
            return L(Session.FreeMode?"FreeHint":"Pre");
        }

        string Formula()
        {
            string denominator = Model.Capped?"4L":"2L";
            return "L = "+F(Model.LengthCm/100.0)+" "+L("Meter")+"     d = "+F(AcousticModel.DiameterM)+" "+L("Meter")+"\n"+
                "fₙ = nc / ("+denominator+" + "+F(1.2,1)+"d)     n = "+(Model.Capped?"1, 3":"1, 2");
        }

        string Comparison()
        {
            if (Session.Saved) return L("Saved")+"  ·  "+L("Series")+" "+Session.Journal.Count/2+"  ·  "+L("Rows");
            if (!Session.ShowTheory) return Formula();
            return L("Theory")+"   "+F(Model.Predict(1))+"   /   "+F(Model.Predict(2))+" "+Hz+
                "\nΔf   "+F(Session.MarkedHz(1).Value-Model.Predict(1))+"   /   "+
                F(Session.MarkedHz(2).Value-Model.Predict(2))+" "+Hz;
        }

        void BuildConfirm()
        {
            confirm=Box(root,"Confirm",0,0,1600,900,new Color(.02f,.06f,.09f,.89f)).rectTransform;
            Box(confirm,"Dialog",382,300,836,262,Slate);
            Label(confirm,"Question",412,335,776,74,30,()=>L("DiscardQ"),Paper,true,true);
            ButtonAt(confirm,"Keep",422,450,365,()=>L("Keep"),()=>pending=null,null,()=>true);
            ButtonAt(confirm,"Discard",814,450,365,()=>L("Discard"),()=>{
                var proceed=pending;
                pending=null;
                proceed();
            });
        }

        void Guard(Action action)
        {
            if (Draft) pending=action;
            else action();
        }

        void Record()
        {
            notice=null;
            if (Session.Recording)
            {
                if (!Session.Stop()) notice="NoData";
                captured=false;
                return;
            }
            if (!Session.FreeMode && !Session.Frozen)
            {
                if (one.text.Length==0 || two.text.Length==0) { notice="Blank"; return; }
                if (!int.TryParse(one.text,out int first) || !int.TryParse(two.text,out int second) ||
                    !Session.Forecast(1,first) || !Session.Forecast(2,second))
                { notice="Limits"; return; }
            }
            if (!Session.Start()) { notice="Limits"; return; }
            captured=Session.Live;
            ResetPlot();
        }

        public void Configure(int length,int temp,bool cap,bool source)
        {
            if (!ObjectsEnabled || Session.Recording) return;
            Guard(()=>{
                if (!Session.Configure((Model.LengthCm+length).ToString(),
                    (Model.TemperatureC+temp).ToString(),Model.Capped^cap,Model.Speaker^source)) return;
                if (!source) one.text=two.text="";
                ResetPlot();
            });
            bench.Refresh();
        }

        void ResetPlot()
        {
            editing=invalid=0;
            notice=null;
            plot.Show(0);
            plot.Select(500);
            plot.Range(false);
        }

        void BuildPlot()
        {
            Label(run,"Graph",34,405,535,51,27,()=>plot.Mode==0?L("Graph"):
                L("Mode")+" "+plot.Mode+"    n = "+Model.Harmonic(plot.Mode)+"    "+F(Model.Predict(plot.Mode))+" "+Hz,Mint,true);
            var area = Rect(run,"Plot",94,510,835,209).gameObject;
            area.AddComponent<CanvasRenderer>();
            plot = area.AddComponent<SpectrumPlot>();
            plot.panel=this;
            for (int i=0;i<5;i++)
            {
                int n=i;
                Label(run,"Y"+i,9,493+i*52,73,34,17,()=>plot.Mode==0?F(Math.Pow(.1,n),n):F(1-n*.5,1),Paper,false,true);
                Label(run,"X"+i,42+i*209,723,104,34,18,()=>plot.Mode==0?(plot.Left+plot.Width*n/4).ToString():
                    n==0?"0":n==4?"ℓ":"",Paper,false,true);
            }
            Label(run,"Legend",34,457,922,44,21,()=>plot.Mode==0?
                L("Log")+"      /      "+Hz+"        "+L("Approx")+" "+F(Model.CutoffHz,0)+" "+Hz:L("Shape"),Gold);
            Label(run,"Cursor",34,774,365,45,24,()=>Session.Display==null?"—":
                plot.Cursor+" "+Hz+"    A "+F(Session.Display[plot.Cursor],4),Gold,true);
            ButtonAt(run,"Minus",408,776,97,()=>"−1",()=>plot.Select(plot.Cursor-1),()=>Session.Frozen && plot.Mode==0);
            ButtonAt(run,"Plus",514,776,97,()=>"+1",()=>plot.Select(plot.Cursor+1),()=>Session.Frozen && plot.Mode==0);
            ButtonAt(run,"Zoom",624,776,130,()=>plot.Width==4000?"×20":"×1",
                ()=>plot.Range(plot.Width==4000),()=>Session.Frozen && plot.Mode==0);
            ButtonAt(run,"Shapes",766,776,195,()=>plot.Mode==2?L("Analyzer"):L("Mode")+" "+(plot.Mode+1),
                ()=>plot.Show((plot.Mode+1)%3),()=>Session.ShowTheory && !Editing);
            Label(run,"Caution",34,832,926,54,19,()=>!Model.Speaker?L("Weak"):L("SpeedHint"));
        }

        void BuildJournal()
        {
            book = Box(root,"Journal",0,87,1600,813,Ink).rectTransform;
            empty=Rect(book,"Empty",0,0,1600,813);
            Label(empty,"Info",160,250,1280,120,31,()=>L("Empty"),Paper,true,true);
            ButtonAt(empty,"Return",630,420,340,()=>L("Back"),ToggleJournal,null,()=>true);
            rows=Rect(book,"Rows",0,0,1600,813);
            ButtonAt(rows,"Prev",64,38,86,()=>"←",()=>page--,()=>page>0);
            ButtonAt(rows,"More",164,38,86,()=>"→",()=>page++,()=>2*page+2<Session.Journal.Count);
            Label(rows,"Series",290,24,1240,72,27,SeriesTitle,Mint,true);
            string[] headings={"n","Forecast","Read","Theory","A","Δf","|Δf| %"};
            for (int i=0;i<headings.Length;i++)
            {
                int col=i;
                int x=54+210*i;
                Label(rows,"Heading"+i,x,135,202,54,22,()=>col>=1&&col<=3?L(headings[col])+" / "+Hz:
                    col==5?"Δf / "+Hz:headings[col],Gold,true,true);
                for (int m=0;m<2;m++)
                {
                    int row=m;
                    Label(rows,"Cell"+i+"_"+m,x,202+row*61,202,54,26,()=>Cell(row,col),Paper,false,true);
                }
            }
            Label(rows,"Compare",62,337,1476,78,23,Match);
            Label(rows,"Reason",62,436,1476,76,28,()=>L(Completed?"Complete":Session.HasCapPair?"Question":"Mismatch"),Mint,true);
            var choices=Rect(rows,"Choices",62,531,1476,46);
            ButtonAt(choices,"Node",0,0,570,()=>L("Wrong"),()=>answer=-1);
            ButtonAt(choices,"Antinode",600,0,570,()=>L("Right"),()=>answer=1);
            update.Add(()=>choices.gameObject.SetActive(Session.HasCapPair && !Completed));
            Label(rows,"Answer",62,601,1476,108,25,()=>answer<0?L("Try"):"",Gold);
            var summary=Box(rows,"Result",62,520,1476,210,Slate);
            Label(summary.transform,"Explanation",28,9,1420,92,25,()=>L("Explain"),Paper,true);
            Label(summary.transform,"SavedResult",28,108,1024,82,23,()=>L("AfterFinish"),Mint);
            ButtonAt(summary.transform,"ReviewData",1080,125,360,()=>L("Back"),ToggleJournal,null,()=>true);
            update.Add(()=>summary.gameObject.SetActive(Completed));
        }

        string SeriesTitle()
        {
            var j=Session.Journal;
            if (j.Count==0) return "";
            var m=j[page*2].Settings;
            return "#"+(page+1)+"    "+Tube(m)+"    "+Source(m)+"    L "+m.LengthCm+" "+L("Cm")+
                "    d 8 "+L("Cm")+"    "+m.TemperatureC+" °C    "+F(m.Speed,1)+" "+L("MS");
        }

        string Match()
        {
            var j=Session.Journal;
            if (j.Count==0) return "";
            var m=j[page*2].Settings;
            var pairs=new List<string>();
            for (int i=0;i<j.Count;i+=2)
            {
                var other=j[i].Settings;
                if (m.CanCompareCap(other) || m.CanCompareSource(other))
                    pairs.Add("#"+j[i].Series+"  "+Tube(other)+"  "+Source(other)+"  "+
                        j[i].Hz+" / "+j[i+1].Hz+" "+Hz);
                if (pairs.Count==2) break;
            }
            return pairs.Count==0?L("Mismatch"):L("Match")+"   "+string.Join("     ",pairs);
        }

        string Cell(int row,int col)
        {
            if (Session.Journal.Count==0) return "";
            var r=Session.Journal[page*2+row];
            switch(col)
            {
                case 0: return r.Harmonic.ToString();
                case 1: return Forecast(r.ForecastHz);
                case 2: return r.Hz.ToString();
                case 3: return F(r.TheoryHz);
                case 4: return F(r.Amplitude,4);
                case 5: return F(r.ErrorHz);
                default: return F(r.ErrorPercent);
            }
        }

        public void Refresh()
        {
            setup.gameObject.SetActive(step<8 && !reading && !Enlarged);
            run.gameObject.SetActive(step>=8 && !reading && !Enlarged);
            leftBase.gameObject.SetActive(!Enlarged);
            rightBase.gameObject.SetActive(!Enlarged);
            empty.gameObject.SetActive(Session.Journal.Count==0);
            rows.gameObject.SetActive(Session.Journal.Count>0);
            confirm.gameObject.SetActive(pending!=null);
            editBar.gameObject.SetActive(Editing);
            markBar.gameObject.SetActive(!Editing && !Session.Saved);
            book.gameObject.SetActive(reading);
            foreach (var draw in update) draw();
            plot.SetVerticesDirty();
        }
    }
}
