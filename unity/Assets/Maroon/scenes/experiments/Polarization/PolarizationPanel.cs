using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace DAAD.Polarization
{
    public sealed partial class PolarizationPanel : MonoBehaviour
    {
        public Font regular, bold;
        public static readonly Color Mint = Hex("#58E4C0");
        static readonly Color Gold = Hex("#FFCC65"), Ink = Hex("#10212E"), Slate = Hex("#263E50"),
            Pale = Hex("#B3CAD7"), White = Hex("#F4FAFF"), Panel = Hex("#162B3B");
        static Color Hex(string code) { ColorUtility.TryParseHtmlString(code, out var c); return c; }

        PolarizationBench bench;
        Canvas canvas;
        RectTransform root;
        Text title, intro, mode, guide, first, second, firstAngle, secondAngle, lockLabel;
        Text signal, angle, meter, save, reset, curve, journal, table, readingCount, scale;
        Text[] languages = new Text[3];
        Slider p, a;
        PolarizationPlot plot;
        GameObject chart;
        int language;
        bool log;
        public float Scale => canvas.scaleFactor;
        public Canvas Surface => canvas;

        string L(string en,string de,string uk) => language == 1 ? de : language == 2 ? uk : en;

        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
            r.anchoredPosition = new Vector2(x,-y);
            r.sizeDelta = new Vector2(w,h);
            return r;
        }

        static Image Box(Transform parent,string name,float x,float y,float w,float h,Color color)
        {
            var image = Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        Text Label(Transform parent,string name,float x,float y,float w,float h,int size,Color color,
            bool strong = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = Rect(parent,name,x,y,w,h).gameObject.AddComponent<Text>();
            t.font = strong ? bold : regular;
            t.fontSize = size;
            t.color = color;
            t.raycastTarget = false;
            t.alignment = align;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = size - 4;
            t.resizeTextMaxSize = size;
            return t;
        }

        Text Key(string name,float x,float y,float w,float h,UnityAction action,int size=20)
        {
            var b = Box(root,name,x,y,w,h,Slate);
            b.raycastTarget = true;
            var button = b.gameObject.AddComponent<Button>();
            button.targetGraphic = b;
            button.onClick.AddListener(action);
            return Label(b.transform,"Caption",6,0,w-12,h,size,White,true,TextAnchor.MiddleCenter);
        }

        static void Style(Text t,Color color,bool active)
        {
            t.transform.parent.GetComponent<Image>().color = active ? color : Slate;
            t.color = active ? Ink : White;
        }

        Slider Dial(float y,Color color,bool isFirst)
        {
            var area = Box(root,isFirst ? "Polarizer angle" : "Analyzer angle",358,y,532,54,Color.clear);
            area.raycastTarget = true;
            var rail = Box(area.transform,"Track",0,25,532,5,Slate);
            for (int i=0;i<=6;++i) Box(rail.transform,"Tick",i*532f/6f,10,2,i%3==0?10:5,Pale);
            var grip = Box(area.transform,"Grip",0,0,20,37,color);
            grip.rectTransform.pivot = Vector2.one*.5f;
            grip.rectTransform.anchoredPosition = Vector2.zero;
            grip.rectTransform.sizeDelta = new Vector2(20,-16);
            var s = area.gameObject.AddComponent<Slider>();
            s.minValue = 0;
            s.maxValue = 180;
            s.wholeNumbers = true;
            s.handleRect = grip.rectTransform;
            s.targetGraphic = grip;
            s.onValueChanged.AddListener(value=>bench.SetAngle(isFirst,value));
            return s;
        }

        public void Setup(PolarizationBench model)
        {
            bench = model;
            canvas = new GameObject("Optics interface",typeof(RectTransform)).AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            root = Rect(canvas.transform,"Polarization",0,0,1600,900);
            root.anchorMin = root.anchorMax = root.pivot = Vector2.one*.5f;
            mode = Label(root,"Section",58,24,950,26,19,Mint,true);
            title = Label(root,"Title",56,52,950,65,50,White,true);
            intro = Label(root,"Principle",58,119,982,62,24,Pale,false,TextAnchor.UpperLeft);
            for(int i=0;i<3;i++)
            {
                int index = i;
                languages[i] = Key("Language "+i,1096+63*i,44,58,46,()=>ChangeLanguage(index));
                languages[i].text = new[]{"EN","DE","UK"}[i];
            }
            reset = Key("Restart",1300,44,130,46,bench.ResetBench);
            guide = Label(root,"Instruction",58,589,988,41,21,White,true,TextAnchor.MiddleCenter);
            Box(root,"Controls",56,632,990,218,Panel);
            Box(root,"P stripe",56,632,6,104,Mint);
            Box(root,"A stripe",56,746,6,104,Gold);
            first = Label(root,"P",88,643,260,55,24,Mint,true);
            second = Label(root,"A",88,749,260,55,24,Gold,true);
            firstAngle = Label(root,"P angle",913,643,105,55,31,White,true,TextAnchor.MiddleRight);
            secondAngle = Label(root,"A angle",913,749,105,55,31,White,true,TextAnchor.MiddleRight);
            p = Dial(643,Mint,true);
            a = Dial(749,Gold,false);
            lockLabel = Key("Link axes",88,803,244,36,bench.ToggleLink,18);
            for(int i=0;i<3;i++)
                Label(root,"Angle scale",313+266*i,808,90,35,18,Pale,false,TextAnchor.MiddleCenter).text=(i*90)+"°";

            Box(root,"Sensor",1096,127,448,723,Panel);
            meter = Label(root,"Signal label",1126,150,392,35,21,Mint,true);
            signal = Label(root,"Signal",1123,185,390,88,68,White,true);
            angle = Label(root,"Relative angle",1128,279,385,40,24,Gold,true);
            Box(root,"Separator",1126,333,386,2,Slate);
            chart = Rect(root,"Graph",0,0,1600,900).gameObject;
            scale = Label(chart.transform,"Legend",1126,347,390,48,19,Pale);
            plot = Rect(chart.transform,"Illuminance",1180,412,310,180).gameObject.AddComponent<PolarizationPlot>();
            plot.bench = bench;
            plot.raycastTarget = false;
            for(int i=0;i<3;i++)
                Label(chart.transform,"Signal ticks",1109,395+i*90,57,34,18,Pale,false,TextAnchor.MiddleRight).text=(100-50*i)+"";
            for(int i=0;i<4;i++)
                Label(chart.transform,"Angle ticks",1145+i*310f/3f,598,70,34,18,Pale,false,TextAnchor.MiddleCenter).text=(30*i)+"°";
            table = Label(root,"Readings",1126,343,390,285,20,White,false,TextAnchor.UpperLeft);
            readingCount = Label(root,"Progress",1126,635,386,38,21,Pale);
            journal = Key("Journal",1126,687,181,48,()=>{log=!log;Refresh();});
            curve = Key("Malus",1317,687,197,48,()=>{log=false;bench.ToggleCurve();});
            save = Key("Record",1126,756,388,66,bench.Record,24);
            SetupLesson();
        }

        public void Refresh()
        {
            for(int i=0;i<3;i++) Style(languages[i],Mint,i==language);
            title.text = L("Polarization of light","Polarisation des Lichts","Поляризація світла");
            mode.text = L("OPTICS    /    MALUS’S LAW","OPTIK    /    GESETZ VON MALUS","ОПТИКА    /    ЗАКОН МАЛЮСА");
            intro.text = L("The first filter sets the direction of the electric field. The second transmits only the component along its own axis.",
                "Der erste Filter legt die Richtung des elektrischen Feldes fest. Der zweite lässt nur die Komponente entlang seiner Achse durch.",
                "Перший фільтр задає напрям електричного поля. Другий пропускає лише складову вздовж своєї осі.");
            reset.text = L("Restart","Neustart","Спочатку");
            first.text = L("Polarizer","Polarisator","Поляризатор");
            second.text = L("Analyzer","Analysator","Аналізатор");
            firstAngle.text = bench.PolarizerAngle+"°";
            secondAngle.text = bench.AnalyzerAngle+"°";
            p.SetValueWithoutNotify(bench.PolarizerAngle);
            a.SetValueWithoutNotify(bench.AnalyzerAngle);
            lockLabel.text = L("Rotate together","Gemeinsam drehen","Обертати разом");
            Style(lockLabel,Mint,bench.Linked);
            meter.text = L("RELATIVE ILLUMINANCE","REL. BELEUCHTUNGSSTÄRKE","ВІДНОСНА ОСВІТЛЕНІСТЬ");
            signal.text = (bench.Signal*100).ToString("0.0")+" %";
            angle.text = L("Angle between axes","Winkel zwischen den Achsen","Кут між осями")+"    "+bench.Angle+"°";
            scale.text = bench.ShowCurve ? "E / E₀ = cos² θ" : L("Model signal (%)","Modellsignal (%)","Сигнал моделі (%)");
            chart.SetActive(!log && !Blind);
            table.gameObject.SetActive(log && !Blind);
            plot.SetVerticesDirty();
            int n=bench.Readings.Count;
            readingCount.text = L("Readings","Messwerte","Відліки")+"    "+n+" / "+PolarizationBench.Limit;
            journal.text = log ? L("Graph","Diagramm","Графік") : L("Table","Tabelle","Таблиця");
            curve.text = L("Theory","Theorie","Теорія");
            Style(curve,Mint,bench.ShowCurve && !log);
            bool full=n==PolarizationBench.Limit;
            save.text = full ? L("Table full","Tabelle voll","Таблиця заповнена") : n==0 ?
                L("Set reference","Referenz setzen","Задати еталон") : L("Record reading","Wert speichern","Записати показ");
            Style(save,Gold,bench.CanRecord);
            save.transform.parent.GetComponent<Button>().interactable=bench.CanRecord;
            guide.text = n==0 ? L("Align both axes at 0° difference and save the 100% reference.",
                "Stelle die Achsen parallel und speichere die Referenz von 100 %.",
                "Сумістіть осі фільтрів і збережіть опорний показ 100 %.")
                : full ? L("Compare your points with the theory curve. At which angle is the signal halved?",
                    "Vergleiche die Punkte mit der Theorie. Bei welchem Winkel halbiert sich das Signal?",
                    "Порівняйте точки з теорією. За якого кута сигнал зменшується вдвічі?")
                : L("Drag a ring up or down. Suggested next angle", "Ziehe einen Ring nach oben oder unten. Nächster Winkel",
                    "Тягніть кільце вгору або вниз. Наступний кут") + "   " + (n<10?n:19-n)*10 + "°"
                    + (n==10 ? L("  (return sweep)", "  (Rückweg)", "  (зворотний хід)") : "");
            RefreshLesson();
            if (!log || Blind) return;
            var lines=new StringBuilder();
            string Entry(int i)
            {
                var point=bench.Readings[i];
                return $"{i+1,2}.  {point.x,3}°  {point.y*100,5:0.0}%";
            }
            for(int i=0;i<Mathf.Min(10,n);++i)
            {
                lines.Append(Entry(i));
                if (i+10<n) lines.Append("      ").Append(Entry(i+10));
                lines.AppendLine();
            }
            table.text = n==0 ? guide.text : lines.ToString();
        }
    }
}
