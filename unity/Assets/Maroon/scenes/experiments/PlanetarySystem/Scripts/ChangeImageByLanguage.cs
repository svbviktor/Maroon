using GEAR.Localization;
using UnityEngine;


namespace Maroon.Experiments.PlanetarySystem
{
    public class ChangeImageByLanguage : MonoBehaviour
    {
        [SerializeField] private Font screenFont;
        private RenderTexture sortingLabels;
        private RenderTexture simulationLabels;
        private RenderTexture chartLabels;

        // Draw the localized UI onto the displays, using the existing screen orientation.
        // Coordinates refer to the 1650 x 960 chart or the rotated start screen.
        private RenderTexture DrawScreen(Texture background, bool rotated,
            params (string key, Rect bounds, int size, bool initial)[] labels)
        {
            var target = new RenderTexture(rotated ? 960 : 1650, rotated ? 1650 : 960, 0)
            {
                hideFlags = HideFlags.DontSave,
                useMipMap = true,
                autoGenerateMips = false
            };
            var previous = RenderTexture.active;
            GL.PushMatrix();
            try
            {
                Graphics.Blit(background, target);
                RenderTexture.active = target;
                GL.LoadPixelMatrix(0, target.width, target.height, 0);
                foreach (var label in labels)
                {
                    var r = label.bounds;
                    var text = LanguageManager.Instance.GetString(label.key);
                    int size = label.size;
                    float width;
                    do
                    {
                        screenFont.RequestCharactersInTexture(text + "I", size, FontStyle.Bold);
                        width = 0;
                        foreach (var ch in text)
                            if (screenFont.GetCharacterInfo(ch, out var glyph, size, FontStyle.Bold))
                                width += glyph.advance;
                        if (width <= r.width - 6 || size <= 14) break;
                        size -= 2;
                    } while (true);
                    var x = r.center.x - width * .5f;
                    var baseline = r.center.y + size * .33f;
                    if (!screenFont.material.SetPass(0)) continue;
                    // Use the solid stem of I for a fully opaque backing in the same font pass.
                    screenFont.GetCharacterInfo('I', out var stem, size, FontStyle.Bold);
                    var ink = (stem.uvBottomLeft + stem.uvTopRight) * .5f;
                    GL.Begin(GL.QUADS);
                    GL.Color(Color.black);
                    Vertex(r.xMin, r.yMax, ink, rotated);
                    Vertex(r.xMin, r.yMin, ink, rotated);
                    Vertex(r.xMax, r.yMin, ink, rotated);
                    Vertex(r.xMax, r.yMax, ink, rotated);
                    for (int i = 0; i < text.Length; i++)
                    {
                        if (!screenFont.GetCharacterInfo(text[i], out var g, size, FontStyle.Bold)) continue;
                        GL.Color(label.initial && i == 0 ? Color.cyan : Color.white);
                        Vertex(x + g.minX, baseline - g.minY, g.uvBottomLeft, rotated);
                        Vertex(x + g.minX, baseline - g.maxY, g.uvTopLeft, rotated);
                        Vertex(x + g.maxX, baseline - g.maxY, g.uvTopRight, rotated);
                        Vertex(x + g.maxX, baseline - g.minY, g.uvBottomRight, rotated);
                        x += g.advance;
                    }
                    GL.End();
                }
                target.GenerateMips();
                return target;
            }
            finally
            {
                GL.PopMatrix();
                RenderTexture.active = previous;
            }
        }

        private static void Vertex(float x, float y, Vector2 uv, bool rotated)
        {
            GL.TexCoord2(uv.x, uv.y);
            GL.Vertex3(rotated ? y : x, rotated ? 1650 - x : y, 0);
        }

        private void DrawUkrainianScreens()
        {
            sortingLabels = DrawScreen(startSortingGameENGTexture, true,
                ("PlanetPlay", new Rect(250, 225, 1150, 218), 190, false),
                ("PlanetSort", new Rect(0, 495, 1650, 280), 182, false));
            simulationLabels = DrawScreen(startSimulationENGTexture, true,
                ("PlanetRun", new Rect(280, 225, 1090, 218), 190, false),
                ("PlanetModel", new Rect(130, 495, 1390, 280), 202, false));
            chartLabels = DrawScreen(sortingGamePlanetChartENGTexture, false,
                ("PlanetarySystem", new Rect(36, 24, 1270, 100), 86, false),
                ("PlanetMnemonic", new Rect(36, 125, 1270, 57), 45, false),
                ("sun_0", new Rect(386, 458, 208, 74), 63, false),
                ("mercury_1", new Rect(540, 614, 172, 39), 31, true),
                ("venus_2", new Rect(635, 790, 155, 48), 37, true),
                ("earth_3", new Rect(757, 632, 139, 44), 36, true),
                ("moon_9", new Rect(793, 594, 104, 37), 29, false),
                ("mars_4", new Rect(857, 748, 132, 47), 36, true),
                ("jupiter_5", new Rect(1160, 732, 157, 50), 37, true),
                ("saturn_6", new Rect(1140, 420, 164, 48), 37, true),
                ("uranus_7", new Rect(1474, 739, 164, 55), 37, true),
                ("neptune_8", new Rect(1321, 449, 210, 48), 37, true));
            sortingGamePlanetChartMaterial.mainTexture = chartLabels;
            startSortingGameMaterial.mainTexture = sortingLabels;
            startSimulationMaterial.mainTexture = simulationLabels;
        }

        private void ReleaseScreens()
        {
            if (chartLabels && sortingGamePlanetChartMaterial.mainTexture == chartLabels)
                sortingGamePlanetChartMaterial.mainTexture = sortingGamePlanetChartENGTexture;
            if (sortingLabels && startSortingGameMaterial.mainTexture == sortingLabels)
                startSortingGameMaterial.mainTexture = startSortingGameENGTexture;
            if (simulationLabels && startSimulationMaterial.mainTexture == simulationLabels)
                startSimulationMaterial.mainTexture = startSimulationENGTexture;
            if (chartLabels) Destroy(chartLabels);
            if (sortingLabels) Destroy(sortingLabels);
            if (simulationLabels) Destroy(simulationLabels);
        }

        [Header("PlanetarySorting Game Planet Chart Image")]
        [SerializeField] private Material sortingGamePlanetChartMaterial;
        [SerializeField] private Texture2D sortingGamePlanetChartDETexture;
        [SerializeField] private Texture2D sortingGamePlanetChartENGTexture;

        [Header("Start Planetary Sorting Game Image")]
        [SerializeField] private Material startSortingGameMaterial;
        [SerializeField] private Texture2D startSortingGameDETexture;
        [SerializeField] private Texture2D startSortingGameENGTexture;

        [Header("Start Planetary System Simulation Image")]
        [SerializeField] private Material startSimulationMaterial;
        [SerializeField] private Texture2D startSimulationDETexture;
        [SerializeField] private Texture2D startSimulationENGTexture;

        //---------------------------------------------------------------------------------------

        /// <summary>
        /// set up listener for language change event
        /// set the initial image
        /// </summary>
        private void Start()
        {
            LanguageManager.Instance.OnLanguageChanged.AddListener(ChangeImageLanguage);
            RefreshMaterials();
        }


        /// <summary>
        /// change image textures depending on language
        /// </summary>
        /// <param name="lang"></param>
        private void ChangeImageLanguage(SystemLanguage lang)
        {
            ReleaseScreens();
            if (lang == SystemLanguage.Ukrainian && screenFont)
            {
                DrawUkrainianScreens();
            }
            else if (lang.Equals(SystemLanguage.German))
            {
                sortingGamePlanetChartMaterial.mainTexture = sortingGamePlanetChartDETexture;
                startSortingGameMaterial.mainTexture = startSortingGameDETexture;
                //same texture in DE and ENG
                startSimulationMaterial.mainTexture = startSimulationDETexture;
            }
            else
            {
                sortingGamePlanetChartMaterial.mainTexture = sortingGamePlanetChartENGTexture;
                startSortingGameMaterial.mainTexture = startSortingGameENGTexture;
                startSimulationMaterial.mainTexture = startSimulationENGTexture;
            }
        }


        /// <summary>
        /// Call ChangeImageLanguage with the current language
        /// </summary>
        public void RefreshMaterials()
        {
            ChangeImageLanguage(LanguageManager.Instance.CurrentLanguage);
        }


        /// <summary>
        /// remove language change listener
        /// </summary>
        private void OnDestroy()
        {
            ReleaseScreens();
            if (LanguageManager.Instance) LanguageManager.Instance.OnLanguageChanged.RemoveListener(ChangeImageLanguage);
        }
    }
}
