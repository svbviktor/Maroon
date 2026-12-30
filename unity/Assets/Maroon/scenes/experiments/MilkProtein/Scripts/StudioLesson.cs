using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DAAD.MilkProtein
{
    // The introductory model uses arbitrary units, independent of the lab standards.
    public sealed partial class StudioPresentation
    {
        private enum LessonPage { Light, Calibration, Milk }
        private LessonPage lessonPage;
        private SystemLanguage lessonLanguage;
        private static SystemLanguage CurrentLessonLanguage =>
            GEAR.Localization.LanguageManager.Instance?.CurrentLanguage ?? SystemLanguage.English;
        private const float InitialConcentration = 4f;
        private const float MaxConcentration = 10f;
        private Slider concentrationSlider;
        private TMP_Text concentrationValue;
        private bool? prediction;
        private SpectroInsideAnimation optics;
        private RectTransform lightPage, calibrationPage, milkPage, selectionRow, signalBar;
        private TMP_Text lessonTitle, question, explanation, next, samplePrompt, observation;
        private TMP_Text lightLabel, lightValue, absorbanceLabel, absorbanceValue, wavelength;
        private TMP_Text challenge, response, procedure, equipment, graphAxis;
        private readonly TMP_Text[] tabs = new TMP_Text[3];
        private readonly TMP_Text[] absorbanceTicks = new TMP_Text[5];
        private readonly TMP_Text[] concentrationTicks = new TMP_Text[5];
        private RectTransform graphPoint, projectionX, projectionY;
        private TMP_Text less, more;
        private readonly Color pale = new Color32(223, 237, 241, 255);
        private readonly Color mint = new Color32(107, 243, 204, 255);

        private TMP_Text LessonText(Transform parent, float x, float y, float width, float height,
            int size, Color color, bool bold = false)
        {
            var label = Text(parent, x, y, width, height, size, color);
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }

        private TMP_Text LessonButton(Transform parent, string name, float x, float y, float width,
            UnityEngine.Events.UnityAction click)
        {
            var rect = Box(parent, name, x, y, width, 80, pale);
            var button = rect.gameObject.AddComponent<Button>();
            var background = rect.GetComponent<Image>();
            background.raycastTarget = true;
            button.targetGraphic = background;
            button.onClick.AddListener(click);
            return Text(rect, 0, 0, width - 24, 70, 32, navy);
        }

        private static void Tint(TMP_Text label, Color background, Color foreground)
        {
            label.transform.parent.GetComponent<Image>().color = background;
            label.color = foreground;
        }

        private void SetupLesson()
        {
            optics = card.GetComponentInChildren<SpectroInsideAnimation>(true);
            foreach (Transform child in card)
                if (child != start.transform) child.gameObject.SetActive(false);

            card.sizeDelta = new Vector2(2100, 1140);
            canvas.Find("LessonLanguageSwitcher")?.SetAsLastSibling();
            Box(card, "Header", 0, 510, 2100, 120, navy);
            lessonTitle = LessonText(card, -578, 510, 840, 94, 52, Color.white, true);
            for (int i = 0; i < tabs.Length; i++)
            {
                var page = (LessonPage)i;
                tabs[i] = LessonButton(card, page.ToString(), -10 + i * 410, 510, 398, () => ShowPage(page));
            }
            question = LessonText(card, 0, 386, 1996, 74, 46, navy, true);
            explanation = LessonText(card, 0, 316, 1996, 62, 33, navy);

            lightPage = Box(card, "Optical path", 0, 34, 1996, 484, Color.clear);
            calibrationPage = Box(card, "Calibration preview", 0, 34, 1996, 484, Color.clear);
            milkPage = Box(card, "Milk protocol", 0, -57, 1996, 666, Color.clear);
            SetupOptics();
            SetupCalibrationPreview();
            procedure = LessonText(milkPage, -410, 0, 1130, 640, 36, navy);
            var materials = Box(milkPage, "Equipment", 612, 0, 770, 648, pale);
            equipment = LessonText(materials, 0, 0, 674, 570, 34, navy);

            SetupConcentrationSlider();
            observation = LessonText(card, 0, -375, 1996, 92, 33, jade, true);
            Box(card, "Footer line", 0, -428, 1996, 3, pale);
            next = LessonButton(card, "Continue lesson", 704, -499, 588,
                () => ShowPage(lessonPage == LessonPage.Light ? LessonPage.Calibration : LessonPage.Milk));
            Tint(next, jade, Color.white);
            startLabel.fontSize = 34;
            startLabel.fontSizeMax = 34;
            startLabel.enableAutoSizing = true;
            OnLessonVisibility(flow.theoryWindow.IsOpen);
        }

        private void OnEnable()
        {
            flow.theoryWindow.OnVisibilityChanged += OnLessonVisibility;
        }

        private void OnDisable()
        {
            if (flow && flow.theoryWindow) flow.theoryWindow.OnVisibilityChanged -= OnLessonVisibility;
        }

        private void OnLessonVisibility(bool open)
        {
            if (!open || !lightPage) return;
            if (flow.Phase == MP_Phase.Theory)
            {
                prediction = null;
                concentrationSlider.SetValueWithoutNotify(InitialConcentration);
                lessonPage = LessonPage.Light;
            }
            ShowPage(lessonPage);
        }

        private void ShowPage(LessonPage page)
        {
            lessonPage = page;
            bool milk = page == LessonPage.Milk;
            lightPage.gameObject.SetActive(page == LessonPage.Light);
            calibrationPage.gameObject.SetActive(page == LessonPage.Calibration);
            milkPage.gameObject.SetActive(milk);
            selectionRow.gameObject.SetActive(!milk);
            observation.gameObject.SetActive(!milk);
            next.transform.parent.gameObject.SetActive(!milk);
            Dock(start, card, milk ? 704 : -704, -499, 588);
            ((RectTransform)start.transform).sizeDelta = new Vector2(588, 80);
            Tint(startLabel, milk ? jade : pale, milk ? Color.white : navy);
            for (int i = 0; i < tabs.Length; i++)
                Tint(tabs[i], i == (int)page ? mint : navy, i == (int)page ? navy : Color.white);
            RefreshLesson();
        }

        private void SetupOptics()
        {
            var diagram = (RectTransform)optics.transform;
            diagram.SetParent(lightPage, false);
            diagram.anchorMin = diagram.anchorMax = diagram.pivot = Vector2.one * 0.5f;
            diagram.sizeDelta = new Vector2(780, 432);
            diagram.localScale = Vector3.one * 1.59f;
            diagram.anchoredPosition = new Vector2(-397, -35);
            foreach (var label in diagram.GetComponentsInChildren<TMP_Text>(true))
            {
                label.color = Color.white;
                label.fontSizeMax = 21;
                label.fontSize = 21;
                label.enableAutoSizing = true;
                label.fontSizeMin = 14;
            }
            // Give the translated labels their own space below the optical components.
            var source = (RectTransform)diagram.Find("LblSource");
            source.anchoredPosition = new Vector2(-301, -86);
            var cuvette = (RectTransform)diagram.Find("LblSample");
            cuvette.anchoredPosition = new Vector2(98, -86);
            cuvette.sizeDelta = new Vector2(186, 36);
            foreach (Transform part in diagram.Find("InstrumentShell"))
                if (part.name.StartsWith("Vent")) part.gameObject.SetActive(false);
            wavelength = Text(diagram, 42, 68, 128, 35, 21, mint);

            var detector = Box(lightPage, "Detector readout", 618, 0, 760, 484, navy);
            lightLabel = LessonText(detector, 0, 181, 668, 66, 32, pale);
            lightValue = LessonText(detector, 0, 97, 668, 98, 75, mint, true);
            var bar = Box(detector, "Blank reference", 0, 20, 666, 20, new Color32(67, 94, 107, 255));
            signalBar = Box(bar, "Transmission", 0, 0, 666, 20, mint);
            signalBar.anchorMin = signalBar.anchorMax = signalBar.pivot = new Vector2(0, 0.5f);
            absorbanceLabel = LessonText(detector, 0, -54, 668, 62, 32, pale);
            absorbanceValue = LessonText(detector, -138, -145, 395, 96, 72, Color.white, true);
            Text(detector, 137, -145, 392, 83, 38, pale).text = "A = log<sub>10</sub>(I<sub>0</sub> / I)";
        }

        private void SetupConcentrationSlider()
        {
            selectionRow = Box(card, "Concentration control", 0, -284, 1996, 110, Color.clear);
            samplePrompt = LessonText(selectionRow, -727, 0, 542, 98, 32, navy, true);
            concentrationValue = Text(selectionRow, 885, 0, 224, 90, 43, jade);
            var track = Box(selectionRow, "Concentration", 156, 0, 1128, 100, Color.clear);
            track.GetComponent<Image>().raycastTarget = true;
            var rail = Box(track, "Track", 0, 0, 1128, 16, new Color32(178, 204, 210, 255));
            var fill = Box(rail, "Fill", 0, 0, 0, 0, jade);
            var handle = Box(track, "Handle", 0, 0, 56, -24, jade);
            handle.GetComponent<Image>().raycastTarget = true;
            Box(handle, "Grip", 0, 0, 6, 38, mint);
            concentrationSlider = track.gameObject.AddComponent<Slider>();
            concentrationSlider.targetGraphic = handle.GetComponent<Image>();
            concentrationSlider.maxValue = MaxConcentration;
            concentrationSlider.fillRect = fill;
            concentrationSlider.handleRect = handle;
            concentrationSlider.SetValueWithoutNotify(InitialConcentration);
            concentrationSlider.onValueChanged.AddListener(UpdateModel);
        }

        private const float PlotLeft = -453, PlotBottom = -104, PlotWidth = 1000, PlotHeight = 272;

        private void SetupCalibrationPreview()
        {
            var chart = Box(calibrationPage, "Ideal calibration", -397, 0, 1202, 484, navy);
            graphAxis = Text(chart, 30, -199, 1010, 64, 30, Color.white);
            Text(chart, -511, 215, 140, 50, 29, mint).text = "A<sub>540</sub>";
            for (int i = 0; i < absorbanceTicks.Length; i++)
            {
                float fraction = (float)i / (absorbanceTicks.Length - 1);
                float y = PlotBottom + PlotHeight * fraction;
                Box(chart, "Grid", PlotLeft + PlotWidth / 2, y, PlotWidth, 2, new Color32(81, 110, 125, 255));
                absorbanceTicks[i] = Text(chart, -516, y, 115, 40, 26, pale);
                concentrationTicks[i] = Text(chart, PlotLeft + PlotWidth * fraction, -144, 108, 40, 26, pale);
            }
            var extent = new Vector2(PlotWidth, PlotHeight);
            var line = Box(chart, "Ideal response", PlotLeft + PlotWidth / 2, PlotBottom + PlotHeight / 2,
                extent.magnitude, 6, mint);
            line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(PlotHeight, PlotWidth) * Mathf.Rad2Deg);
            var amber = new Color32(255, 207, 97, 255);
            projectionX = Box(chart, "Read concentration", 0, 0, 3, 0, amber);
            projectionY = Box(chart, "Read absorbance", 0, 0, 0, 3, amber);
            graphPoint = Box(chart, "Model point", 0, 0, 31, 31, amber);
            graphPoint.localRotation = Quaternion.Euler(0, 0, 45);
            challenge = LessonText(calibrationPage, 619, 152, 750, 160, 37, navy, true);
            less = LessonButton(calibrationPage, "Lower", 423, 7, 358, () => Predict(false));
            more = LessonButton(calibrationPage, "Higher", 815, 7, 358, () => Predict(true));
            response = LessonText(calibrationPage, 619, -145, 750, 176, 33, navy);
        }

        private void Predict(bool higher)
        {
            prediction = higher;
            UpdatePrediction();
        }

        private void UpdatePrediction()
        {
            Tint(less, prediction == false ? navy : pale, prediction == false ? Color.white : navy);
            Tint(more, prediction == true ? jade : pale, prediction == true ? Color.white : navy);
            if (!prediction.HasValue)
                response.text = L("Move the slider and compare the light level with the absorbance.",
                    "Bewege den Regler und vergleiche Lichtintensität und Extinktion.",
                    "Перемістіть повзунок і порівняйте інтенсивність світла з оптичною густиною.");
            else if (prediction.Value)
                response.text = L("Correct. A higher absorbance means less light reaches the detector.",
                    "Richtig. Bei höherer Extinktion erreicht weniger Licht den Detektor.",
                    "Правильно. Що вища оптична густина, то менше світла потрапляє на детектор.");
            else
                response.text = L("Compare both ends of the slider. Where is the point higher? How much light gets through there?",
                    "Vergleiche beide Enden des Reglers. Wo liegt der Punkt höher? Wie viel Licht kommt dort durch?",
                    "Порівняйте обидва крайні положення повзунка. Де точка вище? Скільки світла тоді проходить?");
        }

        private string FormatValue(float value, string format)
        {
            string number = value.ToString(format, CultureInfo.InvariantCulture);
            return lessonLanguage == SystemLanguage.English ? number : number.Replace('.', ',');
        }

        private void UpdateModel(float concentration)
        {
            // Fixed wavelength and path length. Choose the model scale so A = 1 at full scale.
            float absorbance = concentration / MaxConcentration;
            float transmission = Mathf.Pow(10f, -absorbance);
            optics.SetSample(transmission, absorbance);
            concentrationValue.text = FormatValue(concentration, "0.00");
            lightValue.text = FormatValue(transmission * 100f, "0.0") + " %";
            absorbanceValue.text = FormatValue(absorbance, "0.000");
            signalBar.localScale = new Vector3(transmission, 1, 1);

            float x = PlotWidth * concentration / MaxConcentration;
            float y = PlotHeight * absorbance;
            graphPoint.anchoredPosition = new Vector2(PlotLeft + x, PlotBottom + y);
            projectionX.anchoredPosition = new Vector2(PlotLeft + x, PlotBottom + y / 2);
            projectionX.sizeDelta = new Vector2(3, y);
            projectionY.anchoredPosition = new Vector2(PlotLeft + x / 2, PlotBottom + y);
            projectionY.sizeDelta = new Vector2(x, 3);
            if (lessonPage == LessonPage.Calibration)
                observation.text = "A<sub>540</sub> = " + absorbanceValue.text + "        " + lightLabel.text + " = " + lightValue.text;
        }

        private void RefreshLesson()
        {
            lessonLanguage = CurrentLessonLanguage;
            lessonTitle.text = L("Spectrophotometry", "Spektrophotometrie", "Спектрофотометрія");
            tabs[0].text = L("1   Light path", "1   Lichtweg", "1   Хід променя");
            tabs[1].text = L("2   Calibration", "2   Kalibrierung", "2   Калібрування");
            tabs[2].text = L("3   Milk sample", "3   Milchprobe", "3   Проба молока");
            next.text = lessonPage == LessonPage.Light
                ? L("Explore calibration", "Zur Kalibrierung", "До калібрування")
                : L("Apply to milk", "Zur Milchprobe", "До проби молока");
            lightLabel.text = L("Transmittance", "Transmissionsgrad", "Коефіцієнт пропускання") + "   I / I<sub>0</sub>";
            absorbanceLabel.text = L("Absorbance", "Extinktion", "Оптична густина") + "   A<sub>540</sub>";
            wavelength.text = L("540 nm", "540 nm", "540 нм");
            samplePrompt.text = L("Concentration (arbitrary units)", "Konzentration (rel. Einheiten)", "Концентрація (ум. од.)");
            graphAxis.text = samplePrompt.text;
            for (int i = 0; i < absorbanceTicks.Length; i++)
            {
                float fraction = (float)i / (absorbanceTicks.Length - 1);
                absorbanceTicks[i].text = FormatValue(fraction, "0.00");
                concentrationTicks[i].text = FormatValue(fraction * MaxConcentration, "0.#");
            }

            bool introduction = lessonPage == LessonPage.Light;
            question.gameObject.SetActive(!introduction);
            explanation.rectTransform.anchoredPosition = new Vector2(0, introduction ? 363 : 316);
            explanation.rectTransform.sizeDelta = new Vector2(1996, introduction ? 150 : 62);
            explanation.fontSizeMax = introduction ? 39 : 33;
            switch (lessonPage)
            {
                case LessonPage.Light:
                    explanation.text = L(
                        "At a selected wavelength, a spectrophotometer compares the light transmitted by a sample (I) and a blank (I<sub>0</sub>). The less light the sample transmits, the higher its absorbance. A calibration curve relates absorbance to concentration.",
                        "Bei einer festen Wellenlänge vergleicht das Spektrophotometer die Lichtintensität hinter der Probe (I) und der Blindprobe (I<sub>0</sub>). Je weniger Licht die Probe durchlässt, desto höher ist die Extinktion. Die Kalibrierkurve liefert dazu die Konzentration.",
                        "Спектрофотометр порівнює інтенсивність світла, що пройшло крізь досліджувану (I) і холосту (I<sub>0</sub>) проби за заданої довжини хвилі. Що менше світла пропускає проба, то вища її оптична густина. Концентрацію визначають за калібрувальною кривою.");
                    observation.text = L("Move the slider. Watch how the light at the detector and the absorbance change at 540 nm.",
                        "Bewege den Regler. Beobachte, wie sich das Licht am Detektor und die Extinktion bei 540 nm ändern.",
                        "Перемістіть повзунок. Простежте, як змінюються інтенсивність світла на детекторі й оптична густина за 540 нм.");
                    break;
                case LessonPage.Calibration:
                    question.text = L("How can we find an unknown concentration?",
                        "Wie bestimmen wir eine unbekannte Konzentration?",
                        "Як визначити невідому концентрацію?");
                    explanation.text = L("In this ideal model, follow the horizontal guide from absorbance to the line, then go down to read the concentration.",
                        "Gehe in diesem idealen Modell von der Extinktion waagerecht zur Geraden und lies unten die Konzentration ab.",
                        "У цій ідеальній моделі від значення оптичної густини рухайтеся горизонтально до прямої, а потім униз до значення концентрації.");
                    challenge.text = L("Less light reaches the detector. What happens to A<sub>540</sub>?",
                        "Weniger Licht erreicht den Detektor. Wie ändert sich A<sub>540</sub>?",
                        "До детектора доходить менше світла. Як зміниться A<sub>540</sub>?");
                    less.text = L("Decreases", "Sinkt", "Зменшиться");
                    more.text = L("Increases", "Steigt", "Зросте");
                    UpdatePrediction();
                    break;
                case LessonPage.Milk:
                    question.text = L("How much protein is in the milk?", "Wie viel Protein enthält die Milch?",
                        "Скільки білка в молоці?");
                    explanation.text = L("In the biuret reaction, copper(II) ions bind to peptide bonds in proteins. We measure the violet complex at 540 nm.",
                        "Bei der Biuretreaktion binden Kupfer(II)-Ionen an Peptidbindungen der Proteine. Wir messen die Extinktion des violetten Komplexes bei 540 nm.",
                        "Під час біуретової реакції йони міді(II) взаємодіють із пептидними зв’язками білків. Оптичну густину фіолетового розчину вимірюємо за 540 нм.");
                    procedure.text = "<b>" + MilkHints.T("mp_theory_steps_header") + "</b>\n\n" +
                        MilkHints.T("mp_theory_steps").Replace("\n", "\n\n");
                    equipment.text = "<b>" + MilkHints.T("mp_theory_equipment_header") + "</b>\n\n" +
                        MilkHints.T("mp_theory_equipment").Replace("\n", "\n\n");
                    break;
            }
            UpdateModel(concentrationSlider.value);
        }
    }
}
