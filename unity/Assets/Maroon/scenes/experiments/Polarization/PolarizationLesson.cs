using UnityEngine;
using UnityEngine.UI;
using GEAR.Localization;

namespace DAAD.Polarization
{
    public sealed partial class PolarizationPanel
    {
        enum Page { Measure, Field, Predict, Explain, Half, Together, Result }
        Page page;
        Text measure, field, challenge, leave, question, detail, next, hidden;
        Text[] choices = new Text[3];
        Image card;
        FieldDiagram diagram;
        int prediction;
        bool tried;
        LanguageManager languagesSource;
        Maroon.GlobalEntities.SceneManager manager;
        public bool TaskComplete { get; private set; }
        public bool PredictionMade { get; private set; }
        public bool BenchVisible => !card.gameObject.activeSelf;
        public bool Frozen => page == Page.Predict || page == Page.Explain;
        bool Blind => page == Page.Half || page == Page.Predict;
        bool Task => page >= Page.Predict;

        void SetupLesson()
        {
            bool platform = gameObject.scene.name.EndsWith(".pc") || gameObject.scene.name.EndsWith(".vr");
            if (platform)
            {
                manager = Maroon.GlobalEntities.SceneManager.Instance;
                if (manager != null)
                {
                    var current = manager.GetSceneAssetBySceneName(gameObject.scene.name);
                    if (current != null) manager.AddToSceneHistory(current);
                }
            }
            languagesSource = LanguageManager.Instance;
            if (languagesSource)
            {
                languagesSource.OnLanguageChanged.AddListener(SyncLanguage);
                SyncLanguage(languagesSource.CurrentLanguage);
            }
            leave = Key("Leave",1440,44,104,46,()=>manager.LoadPreviousScene());
            leave.transform.parent.gameObject.SetActive(manager != null);

            measure = Key("Measure",56,540,318,46,()=>Go(Page.Measure));
            field = Key("Field",386,540,318,46,()=>Go(Page.Field));
            challenge = Key("Challenge",716,540,330,46,()=>Go(Page.Predict));
            card = Box(root,"Field view",56,188,990,340,Panel);
            card.raycastTarget = true;
            diagram = Rect(card.transform,"Projection",26,15,310,310).gameObject.AddComponent<FieldDiagram>();
            diagram.bench = bench;
            diagram.raycastTarget = false;
            question = Label(card.transform,"Question",363,20,595,86,30,White,true);
            detail = Label(card.transform,"Explanation",363,116,590,133,23,Pale);
            next = Key("Continue",419,446,570,58,Advance,22);
            for (int i=0;i<3;i++)
            {
                int value = new[]{25,50,75}[i];
                choices[i]=Key("Predict "+value,419+194*i,446,182,58,()=>{prediction=value;PredictionMade=true;Go(Page.Explain);},24);
                choices[i].text=value+" %";
            }
            hidden = Label(root,"Task prompt",1126,365,388,250,27,White,true,TextAnchor.MiddleCenter);
        }

        void SyncLanguage(SystemLanguage lang)
        {
            language = lang == SystemLanguage.German ? 1 : lang == SystemLanguage.Ukrainian ? 2 : 0;
            if (card) Refresh();
        }

        void ChangeLanguage(int index)
        {
            language = index;
            if (languagesSource && manager != null)
                languagesSource.SetLanguage(index==1?"German":index==2?"Ukrainian":"English");
            Refresh();
        }

        void OnDestroy()
        {
            if (languagesSource) languagesSource.OnLanguageChanged.RemoveListener(SyncLanguage);
            if (canvas) Destroy(canvas.gameObject);
        }

        internal void ResetLesson()
        {
            page=Page.Measure;
            tried=TaskComplete=PredictionMade=log=false;
        }

        void Go(Page target)
        {
            bool ownedLink = page==Page.Together || page==Page.Result;
            page=target;
            tried=log=false;
            if (target==Page.Predict) bench.SetPair(0,60,false);
            else if (target==Page.Half) bench.SetPair(0,0,false);
            else if (target==Page.Together) bench.SetPair(0,45,true);
            else if (ownedLink && !Task && bench.Linked) bench.ToggleLink();
            else Refresh();
        }

        void Advance()
        {
            switch(page)
            {
                case Page.Field: Go(Page.Predict); break;
                case Page.Explain: Go(Page.Half); break;
                case Page.Half:
                    if (bench.Angle==45) Go(Page.Together);
                    else { tried=true; Refresh(); }
                    break;
                case Page.Together:
                    if (bench.PolarizerAngle>=30 && bench.PolarizerAngle<=150 && bench.Angle==45)
                    {
                        TaskComplete=true;
                        Go(Page.Result);
                    }
                    else { tried=true; Refresh(); }
                    break;
                case Page.Result: Go(Page.Measure); break;
            }
        }

        void RefreshLesson()
        {
            leave.text=L("Back","Zurück","Назад");
            measure.text=L("Measure","Messen","Вимірювання");
            field.text=L("Field projection","Feldprojektion","Проєкція поля");
            challenge.text=L("Challenge","Aufgabe","Завдання");
            Style(measure,Mint,page==Page.Measure);
            Style(field,Mint,page==Page.Field);
            Style(challenge,Gold,Task);
            lockLabel.transform.parent.GetComponent<Button>().interactable=!Task;
            foreach (var t in new[]{journal,curve,save}) t.transform.parent.gameObject.SetActive(!Task);
            readingCount.gameObject.SetActive(!Task);
            hidden.gameObject.SetActive(Blind);
            if (Blind)
            {
                angle.text="";
                firstAngle.text=secondAngle.text="—";
                hidden.text = page==Page.Half ? L("Target: 50 %","Ziel: 50 %","Мета: 50 %")
                    : L("Make a prediction.","Gib eine Prognose ab.","Зробіть прогноз.");
                if (page==Page.Predict) signal.text="? %";
            }
            p.interactable = !Frozen && page!=Page.Half;
            a.interactable = !Frozen;
            foreach (Transform child in root)
                if (child.name=="Angle scale") child.gameObject.SetActive(!Blind);
            bool show=page!=Page.Measure || bench.InVR;
            card.gameObject.SetActive(show);
            next.transform.parent.gameObject.SetActive(page!=Page.Measure && page!=Page.Predict);
            Style(next,Mint,true);
            foreach (var t in choices) t.transform.parent.gameObject.SetActive(page==Page.Predict);
            if (!show) return;
            diagram.hideProjection=page==Page.Predict || page==Page.Half;
            diagram.SetVerticesDirty();
            if (page==Page.Measure || page==Page.Field)
            {
                question.text=L("Field amplitude and light","Feldstärke und Licht","Амплітуда поля і світло");
                detail.text=L("Mint shows the field after the first filter. Gold shows its projection onto the second axis.",
                    "Türkis zeigt das Feld nach dem ersten Filter. Gold zeigt seine Projektion auf die zweite Achse.",
                    "Бірюзовий вектор — поле після першого фільтра. Золотий — його проєкція на другу вісь.")
                    +"\n"+L("Amplitude","Amplitude","Амплітуда")+"  "+Mathf.Sqrt(bench.Signal).ToString("P1")+"     "+
                    L("Light","Licht","Світло")+"  "+bench.Signal.ToString("P1");
                if(page==Page.Field) guide.text=L("Turn the analyzer. The signal is the square of the amplitude ratio.",
                    "Drehe den Analysator. Das Signal ist das Quadrat des Amplitudenverhältnisses.",
                    "Обертайте аналізатор. Сигнал дорівнює квадрату відношення амплітуд.");
                next.text=challenge.text;
                return;
            }
            guide.text=L("Your readings are saved. Select Measure to return.","Deine Werte bleiben erhalten. Zurück mit Messen.",
                "Покази збережено. Поверніться через «Вимірювання».");
            next.text=L("Check","Prüfen","Перевірити");
            switch(page)
            {
                case Page.Predict:
                    question.text=L("How much light at 60°?","Wie viel Licht bei 60°?","Скільки світла за кута 60°?");
                    detail.text=L("The field amplitude drops to one half. Predict the sensor reading relative to parallel filters.",
                        "Die Feldamplitude halbiert sich. Wie groß ist das Signal im Vergleich zu parallelen Filtern?",
                        "Амплітуда поля зменшилася вдвічі. Яким буде показ датчика відносно паралельних фільтрів?");
                    break;
                case Page.Explain:
                    question.text=(prediction==25?L("Correct","Richtig","Правильно"):L("Your prediction","Deine Prognose","Ваш прогноз"))+"   "+prediction+" %";
                    detail.text=L("At 60° the projection is half as long. Illuminance scales with its square.",
                        "Bei 60° ist die Projektion halb so lang. Die Beleuchtungsstärke ist proportional zu ihrem Quadrat.",
                        "За кута 60° довжина проєкції вдвічі менша. Освітленість пропорційна її квадрату.")+"\ncos² 60° = 0.5 × 0.5 = 25 %";
                    next.text=L("Find half the light","Halbe Beleuchtungsstärke finden","Знайти половину освітленості");
                    break;
                case Page.Half:
                    question.text=L("Find the half-light position","Finde die Stellung für 50 %","Знайдіть положення для 50 %");
                    detail.text=tried && bench.Angle!=45 ? L("Adjust the analyzer until the meter reads 50 %. Try again.",
                        "Drehe weiter, bis der Sensor 50 % anzeigt. Versuche es erneut.","Обертайте далі, поки датчик не покаже 50 %. Спробуйте ще раз.")
                        : L("Move the gold slider until the sensor reads half the reference. Then check your setting.",
                            "Bewege den goldenen Regler bis zur Hälfte des Referenzwerts. Prüfe deine Einstellung.",
                            "Золотим повзунком установіть половину опорного показу й перевірте результат.");
                    break;
                case Page.Together:
                    question.text=L("45° gives 50 %. What if both turn?","45° ergibt 50 %. Was passiert beim gemeinsamen Drehen?","45° дає 50 %. А якщо повернути обидва фільтри?");
                    detail.text=L("The axes are linked. Set the first one between 30° and 150°. Watch the signal.",
                        "Die Achsen sind gekoppelt. Stelle die erste zwischen 30° und 150° ein. Beobachte das Signal.",
                        "Осі зв’язані. Встановіть першу між 30° і 150°. Стежте за сигналом.");
                    if (tried) next.text=L("Check again","Erneut prüfen","Перевірити ще раз");
                    break;
                case Page.Result:
                    question.text=L("The signal stays at 50 %","Das Signal bleibt bei 50 %","Сигнал залишається 50 %");
                    detail.text=L("With unpolarized input, only the angle between the two axes matters. Both turned, but their separation stayed at 45°.",
                        "Bei unpolarisiertem Licht zählt nur der Winkel zwischen den Achsen. Er blieb beim Drehen 45°.",
                        "Для неполяризованого світла важливий лише кут між осями фільтрів. Він залишився 45°.");
                    next.text=measure.text;
                    break;
            }
        }
    }
}
