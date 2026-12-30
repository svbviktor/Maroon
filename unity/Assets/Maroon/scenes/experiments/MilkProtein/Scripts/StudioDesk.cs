using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GEAR.Localization;
using System.Linq;

namespace DAAD.MilkProtein
{
    public sealed partial class StudioPresentation
    {
        private bool journalOpen, enlarged, wasArmed, confirmed, wasTiming;
        internal static string Instruction(string key, string fallback)
        {
            if (key == "mp_hint_pour_milk")
            {
                if (UnityEngine.XR.XRSettings.isDeviceActive)
                    return L("Hold the trigger to move the pipette. Release over the tube to dispense 2 mL of milk.",
                        "Halte den Abzug und führe die Pipette über das Reagenzglas. Lass los, um 2 ml Milch abzugeben.",
                        "Утримуйте курок і перенесіть піпетку до пробірки. Відпустіть над нею, щоб додати 2 мл молока.");
                return L("Drag the pipette to the test tube to add 2 mL of milk, or click the flask.",
                    "Ziehe die Pipette zum Reagenzglas oder klicke auf den Kolben, um 2 ml Milch zuzugeben.",
                    "Перетягніть піпетку до пробірки або натисніть на колбу, щоб додати 2 мл молока.");
            }
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.EndsWith(".vr")
                && UnityEngine.XR.XRSettings.isDeviceActive)
            {
                if (key == "mp_hint_seat_standard")
                    return L("Hold the trigger to move {0} to the ring. Tap for automatic placement.",
                        "Halte den Abzug und führe {0} zum Ring. Kurz drücken für automatisches Einsetzen.",
                        "Утримуйте курок і перенесіть «{0}» до кільця. Коротке натискання встановить кювету автоматично.");
                if (key == "mp_hint_seat_sample")
                    return L("Hold the trigger to move the sample cuvette. Release over the ring.",
                        "Halte den Abzug und bewege die Probenküvette. Lass über dem Ring los.",
                        "Утримуйте курок, щоб перенести кювету з пробою. Відпустіть над кільцем.");
            }
            else if (!UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.EndsWith(".vr"))
            {
                if (key == "mp_hint_seat_standard")
                    return L("Drag cuvette {0} to the marked slot or click it.",
                        "Ziehe die Küvette für {0} zur Markierung oder klicke sie an.",
                        "Перетягніть кювету «{0}» до позначеного гнізда або натисніть на неї.");
                if (key == "mp_hint_seat_sample")
                    return L("Drag the sample cuvette to the marked slot or click it.",
                        "Ziehe die Probenküvette zur Markierung oder klicke sie an.",
                        "Перетягніть кювету з пробою до позначеного гнізда або натисніть на неї.");
            }
            switch(key)
            {
                case "mp_hint_pour_water":
                    return L("Move the pipette from the water flask to the test tube. Release to add 18 mL of distilled water.",
                        "Führe die Pipette vom Wasserkolben zum Reagenzglas. Lass los, um 18 ml destilliertes Wasser zuzugeben.",
                        "Перенесіть піпетку з колби з водою до пробірки. Відпустіть, щоб додати 18 мл дистильованої води.");
                case "mp_hint_transfer_sample":
                    return L("Move the pipette from the test tube to the cuvette. Release to transfer 2 mL of diluted milk.",
                        "Führe die Pipette vom Reagenzglas zur Küvette. Lass los, um 2 ml verdünnte Milch zu übertragen.",
                        "Перенесіть піпетку з пробірки до кювети. Відпустіть, щоб додати 2 мл розведеного молока.");
                case "mp_hint_add_reagent":
                    return L("Move the pipette from the reagent flask to the cuvette. Release to add 8 mL of biuret reagent.",
                        "Führe die Pipette vom Reagenzkolben zur Küvette. Lass los, um 8 ml Biuret-Reagenz zuzugeben.",
                        "Перенесіть піпетку з колби з реактивом до кювети. Відпустіть, щоб додати 8 мл біуретового реактиву.");
                case "mp_hint_measure_standard": return L("Press START to measure {0}.","START drücken, um {0} zu messen.","Натисніть START, щоб виміряти {0}.");
                case "mp_hint_measure_sample": return L("Press START to measure the sample.","START drücken, um die Probe zu messen.","Натисніть START, щоб виміряти зразок.");
                case "mp_hint_build_trend": return L("All six points are ready. Select Build calibration line below the chart.","Sechs Punkte sind erfasst. Unter dem Diagramm Kalibriergerade erstellen wählen.","Усі шість точок нанесено. Натисніть «Побудувати калібрувальну пряму» під графіком.");
                default: return fallback.Replace(" (DistilledWater)","").Replace(" (BiuretReagent)","").Replace(" (MilkSample)","");
            }
        }
        private RectTransform desk, lcd, clock, pointer, wire, dial, chartBar;
        private TMP_Text reading, timeText, caption, status, progress, journalLabel, displayLabel, actionLabel;
        private Button journal, display;
        private Renderer key;
        private RectTransform lidAction;
        private TMP_Text lidLabel;
        private Material keyPaint;
        private Color original;
        private Vector3 rest;
        private float pressTime = -1;
        private Camera view;
        private bool worldPanel;
        private readonly Color navy = new Color32(19,49,67,255), jade = new Color32(5,118,111,255);
        private static string L(string en,string de,string uk)
        {
            var lm=LanguageManager.Instance;
            if(lm==null) return en;
            switch(lm.CurrentLanguage){case SystemLanguage.German:return de; case SystemLanguage.Ukrainian:return uk;default:return en;}
        }
        private static RectTransform Box(Transform root,string name,float x,float y,float w,float h,Color color)
        {
            var g=new GameObject(name,typeof(RectTransform),typeof(Image));
            g.layer=root.gameObject.layer;
            var r=(RectTransform)g.transform;r.SetParent(root,false);
            r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);
            var i=g.GetComponent<Image>();i.color=color;i.raycastTarget=false;
            return r;
        }
        private TMP_Text Text(Transform root,float x,float y,float w,float h,int size,Color color)
        {
            var g=new GameObject("Caption",typeof(RectTransform),typeof(TextMeshProUGUI));
            g.layer=root.gameObject.layer;
            var t=g.GetComponent<TextMeshProUGUI>();var r=t.rectTransform;r.SetParent(root,false);
            r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);
            t.font=table.font;t.color=color;t.alignment=TextAlignmentOptions.Center;t.fontStyle=FontStyles.Bold;
            t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMax=size;t.fontSizeMin=size*.55f;t.raycastTarget=false;
            return t;
        }
        private static void Dock(Button b,Transform root,float x,float y,float width)
        {
            var r=(RectTransform)b.transform;r.SetParent(root,false);r.localScale=Vector3.one;
            r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(width,60);
        }
        private void SetupDesk()
        {
            SetupTransfer();view=Camera.main;
            worldPanel = canvas.GetComponentInParent<Canvas>().rootCanvas.renderMode == RenderMode.WorldSpace;
            // This fixed bench view includes the room and its lighting behind the instrument.
            if (!worldPanel && view) view.cullingMask |= LayerMask.GetMask("Inventary");
            key=flow.spectro.GetComponentsInChildren<Renderer>().First(r=>r.name=="Button_ENTER_START");
            var lid = flow.spectro.LidPivot.GetComponentsInChildren<Renderer>().First(r => r.name == "Lid");
            StudioInstrumentControl.Bind(lid, flow, true);
            StudioInstrumentControl.Bind(key, flow, false);
            // The original box covered the entire housing, including both controls.
            var housing = flow.spectro.GetComponent<BoxCollider>();
            if (housing) housing.enabled = false;
            keyPaint=key.material;original=keyPaint.color;rest=key.transform.localPosition;
            desk=Box(canvas,"Studio controls",0,0,0,0,Color.clear);
            desk.anchorMin=Vector2.zero;desk.anchorMax=Vector2.one;desk.sizeDelta=Vector2.zero;
            desk.SetSiblingIndex(flow.theoryWindow.transform.GetSiblingIndex());
            chartBar=Box(desk,"Chart actions",443,-521,706,72,navy);
            chartBar.anchorMin=chartBar.anchorMax=Vector2.up;
            progress=Text(chartBar,-170,0,335,54,23,Color.white);
            Dock(auto,chartBar,171,0,350);Dock(trend,chartBar,0,0,652);Dock(read,chartBar,0,0,652);
            actionLabel=trend.GetComponentInChildren<TMP_Text>(true);actionLabel.fontSizeMax=28;
            var tools=Box(desk,"Notebook tools",-395,139,748,76,navy);tools.anchorMin=tools.anchorMax=Vector2.right;
            journal=Instantiate(theory,tools);journal.name="Journal";Dock(journal,tools,-246,0,234);
            journalLabel=journal.GetComponentInChildren<TMP_Text>(true);journal.onClick.AddListener(()=>journalOpen=!journalOpen);
            Dock(theory,tools,-45,0,150);
            display=hud.transform.Find("ButtonHologram").GetComponent<Button>();Dock(display,tools,200,0,324);
            displayLabel=display.GetComponentInChildren<TMP_Text>(true);
            display.onClick.AddListener(() => {
                enlarged = !enlarged;
                if (enlarged) journalOpen = false;
            });
            var panel=(RectTransform)hud.transform;panel.anchoredPosition=new Vector2(-21,184);panel.sizeDelta=new Vector2(752,490);
            hud.transform.Find("WhatText").gameObject.SetActive(false);
            Dock(hud.transform.Find("ButtonWhy").GetComponent<Button>(),panel,-178,-205,338);
            Dock(hud.transform.Find("ButtonDoIt").GetComponent<Button>(),panel,178,-205,338);
            var why=(RectTransform)hud.transform.Find("WhyText");why.anchoredPosition=new Vector2(22,-74);why.sizeDelta=new Vector2(708,134);
            var summary=Text(panel,0,101,695,134,25,navy);summary.name="Notebook heading";status=summary;
            wire=Box(desk,"LCD connector",0,0,1,4,navy);
            lcd=Box(desk,"LCD zoom",0,0,340,181,navy);
            Box(lcd,"LCD glass",0,0,318,159,new Color32(206,229,193,255));
            reading=Text(lcd,0,0,306,150,40,navy);
            pointer=Box(desk,"START",0,0,144,50,jade);Text(pointer,0,0,132,44,24,Color.white).text="START";
            var hit=Box(pointer,"Key target",0,-38,144,126,Color.clear);hit.GetComponent<Image>().raycastTarget=true;
            var btn=hit.gameObject.AddComponent<Button>();btn.targetGraphic=hit.GetComponent<Image>();btn.onClick.AddListener(()=>{if(Armed) flow.OnSpectroClicked();});
            Box(pointer,"Marker",0,-34,18,18,jade).localRotation=Quaternion.Euler(0,0,45);
            lidAction = Box(desk, "Chamber lid", 0, 0, 285, 66, navy);
            lidLabel = Text(lidAction, 0, 0, 265, 58, 30, Color.white);
            var lidButton = lidAction.gameObject.AddComponent<Button>();
            lidButton.targetGraphic = lidAction.GetComponent<Image>();
            lidButton.targetGraphic.raycastTarget = true;
            lidButton.onClick.AddListener(flow.OnLidClicked);
            clock=Box(desk,"Incubation",0,80,528,282,navy);
            caption=Text(clock,0,100,492,55,31,Color.white);
            timeText=Text(clock,94,-8,300,142,78,Color.white);
            dial=Box(clock,"Dial",-151,-9,0,0,Color.clear);
            for(int i=0;i<60;i++){
                float a=i*Mathf.PI/30;
                Box(dial,"Tick",76*Mathf.Sin(a),76*Mathf.Cos(a),i%5==0?7:4,i%5==0?17:9,Color.white).localRotation=Quaternion.Euler(0,0,-6*i);
            }
            var hand=Box(dial,"Hand",0,0,6,62,Color.white);hand.pivot=new Vector2(.5f,0);
            Text(clock,71,-102,335,45,23,new Color(.5f,1,.9f)).text="20:00   /   ×120";
            foreach(var vessel in new[]{flow.sampleTube,flow.sampleCuvette}) {
                var liquid=vessel.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r=>r.name.EndsWith("_Liquid"));
                if(liquid) liquid.enabled=false;
            }
        }
        private bool Armed => flow.CanStartMeasurement;
        private Vector2 Project(Vector3 p){var v=view.WorldToViewportPoint(p);return Vector2.Scale(new Vector2(v.x-.5f,v.y-.5f),canvas.rect.size);}
        private void UpdateDesk(bool open)
        {
            desk.gameObject.SetActive(!open);
            bool curve=flow.Phase==MP_Phase.Curve, sample=flow.Phase==MP_Phase.Sample, done=flow.Phase==MP_Phase.Done;
            bool timing=flow.IncubationLeft>=0;
            if(timing || done) journalOpen=false;
            if(timing && !wasTiming) flow.dialogueManager.ShowMessage(L("Incubation in progress. Watch the sample change color.","Inkubation läuft. Beobachten Sie die Farbänderung.","Триває інкубація. Спостерігайте за зміною кольору зразка."));
            wasTiming=timing;
            if(confirmed!=flow.TrendBuilt){confirmed=flow.TrendBuilt;if(confirmed && curve) flow.dialogueManager.ShowMessage(L("Check the line and R², then continue below the chart.","Gerade und R² prüfen. Unter dem Diagramm fortfahren.","Перевірте пряму та R² і продовжте під графіком."));}
            if(open) return;
            journal.interactable=!done&&!timing;
            display.interactable=!timing && (!sample || flow.Step>=5);
            journalLabel.text=L("Lab journal","Laborbuch","Журнал");displayLabel.text=L("Enlarge display","Anzeige vergrößern","Збільшити дисплей");
            status.gameObject.SetActive(!hud.transform.Find("WhyText").gameObject.activeSelf);
            status.text=done?L("Measurement complete","Messung abgeschlossen","Вимірювання завершено"):L("Measurement log","Messprotokoll","Журнал вимірювань");
            chartBar.gameObject.SetActive(!done && (!sample || flow.Step==7 && flow.controller.SampleMeasured));
            progress.gameObject.SetActive(!curve&&!sample);
            progress.text=flow.StandardsRead+" / "+flow.calibrationCuvettes.Length+"    ·    540 nm";
            if(curve){
                actionLabel.text=confirmed ? "R² = "+flow.controller.rSquared.ToString("0.000")+"    ·    "+L("Continue to milk","Weiter zur Milch","Перейти до молока") : L("Build calibration line","Kalibriergerade erstellen","Побудувати калібрувальну пряму");
                trend.image.color=Color.Lerp(jade,new Color(.03f,.59f,.52f),.5f+.5f*Mathf.Sin(Time.time*4));
            }
            bool armed=Armed;
            if(armed&&!wasArmed || flow.episode.Running){enlarged=true;journalOpen=false;}
            if(!armed && wasArmed && flow.spectro.LidClosed && flow.Busy) pressTime=Time.time;
            wasArmed=armed;
            key.transform.localPosition=rest+(Time.time-pressTime<.14f?key.transform.parent.InverseTransformVector(Vector3.down*.0018f):Vector3.zero);
            keyPaint.color=armed?Color.Lerp(Color.green,Color.white,Mathf.PingPong(Time.time*1.6f,.7f)):original;
            pointer.gameObject.SetActive(armed);
            lidAction.gameObject.SetActive(flow.CanToggleLid);
            if (flow.CanToggleLid)
            {
                bool closed = flow.spectro.LidClosed;
                lidLabel.text = closed ? L("Open lid", "Deckel öffnen", "Відкрити кришку")
                    : L("Close lid", "Deckel schließen", "Закрити кришку");
                lidAction.GetComponent<Image>().color = !closed && flow.spectro.HasSample ? jade : navy;
                lidAction.anchoredPosition = worldPanel ? new Vector2(-285, -180)
                    : Project(flow.spectro.SocketPosition) + new Vector2(-240, 82);
            }
            pointer.anchoredPosition = worldPanel ? new Vector2(0, -180) : Project(key.bounds.center)+Vector2.up*65;
            if(journalOpen || timing || sample && flow.Step<5 && !flow.spectro.LastOutOfRange) enlarged=false;
            lcd.gameObject.SetActive(enlarged);wire.gameObject.SetActive(enlarged && !worldPanel);
            if (enlarged && worldPanel)
            {
                lcd.anchoredPosition = Vector2.zero;
                reading.text = flow.spectro.LcdText.text;
            }
            else if(enlarged){
                var point=Project(flow.spectro.LcdText.transform.position);
                // Leave the hint above the instrument and the lid on its left unobstructed.
                float x = Mathf.Min(Project(key.bounds.center).x + 355, canvas.rect.width * .5f - 190);
                // At the end the journal stays open and the central hint disappears.
                lcd.anchoredPosition = done
                    ? new Vector2(0, Mathf.Min(point.y + 140, canvas.rect.height * .5f - 108))
                    : new Vector2(x, point.y - 36);
                var end = lcd.anchoredPosition + (done ? new Vector2(150, -84) : Vector2.left * 170);
                if(reading.text!=flow.spectro.LcdText.text)reading.text=flow.spectro.LcdText.text;
                wire.anchoredPosition=(point+end)*.5f;wire.sizeDelta=new Vector2((end-point).magnitude,4);wire.right=end-point;
            }
            clock.gameObject.SetActive(timing);
            if(timing){
                float left=flow.IncubationLeft;
                int sec=Mathf.CeilToInt(left*flow.incubationMinutes*60);
                caption.text=sec==0?L("Sample ready","Probe bereit","Зразок готовий"):L("Incubation · accelerated","Inkubation · Zeitraffer","Інкубація · прискорено");
                timeText.text=$"{sec/60:00}:{sec%60:00}";
                for(int i=0;i<60;i++)dial.GetChild(i).GetComponent<Image>().color=i<60*(1-left)?new Color(.22f,.9f,.77f):Color.gray;
                dial.GetChild(60).localRotation=Quaternion.Euler(0,0,360*left);
                if(cellFill)Tint(cellFill,Color.Lerp(new Color(.13f,.37f,.92f),new Color(.59f,.19f,.8f),1-left));
            }
        }
        private void OnDestroy(){if(keyPaint)Destroy(keyPaint);}
    }
}
