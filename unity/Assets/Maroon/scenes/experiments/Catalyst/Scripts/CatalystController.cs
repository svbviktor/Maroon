using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using GameLabGraz.QuestManager;
using GEAR.Gadgets.Extensions;
using GEAR.Localization;
using Maroon.Physics;
using Maroon.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using XCharts;
using Random = UnityEngine.Random;

namespace Maroon.Chemistry.Catalyst
{
    public class CatalystController : MonoBehaviour, IResetObject
    {
        [Header("Simulation Parameters")]
        [SerializeField] protected QuantityFloat temperature;
        [SerializeField] protected QuantityFloat partialPressure;
        [SerializeField] protected int numberSpawnedO2Molecules;
        [SerializeField] protected int numberSpawnedCOMolecules;
        [SerializeField] protected Material catalystBoxMaterial;
        [SerializeField] protected ParticleSystem pressureParticleSystem;

        public float Temperature => temperature.Value;
        public float PartialPressure => partialPressure.Value;

        [Header("Catalyst specific objects")]
        [SerializeField] protected CatalystReactor catalystReactor;
        [SerializeField] protected CatalystSurface catalystSurfacePrefab;
        [SerializeField] protected GameObject catalystReactionBoxGameObject;
        [SerializeField] protected Transform catalystReactionBoxPlayerSpawnTransform;
        [SerializeField] protected Transform experimentRoomPlayerSpawnTransform;
        [SerializeField] protected Transform catalystSurfaceSpawnTransform;

        [Header("Molecule Prefabs")]
        [SerializeField] protected Molecule oMoleculePrefab;
        [SerializeField] protected Molecule o2MoleculePrefab;
        [SerializeField] protected Molecule coMoleculePrefab;
        [SerializeField] protected Molecule co2MoleculePrefab;

        [Header("Player specific objects")]
        [SerializeField] protected GameObject player;

        [Header("UI Elements")]
        [SerializeField] protected TextMeshProUGUI stepWiseEnableText;
        [SerializeField] protected TextMeshProUGUI currentStepText;
        [SerializeField] protected TextMeshProUGUI interactiveSimulationText;
        [SerializeField] protected TextMeshProUGUI turnOverRateText;
        [SerializeField] protected QuantityPropertyView temperatureView;
        [SerializeField] protected QuantityPropertyView partialPressureView;
        [SerializeField] protected WhiteboardController whiteboardController;
        [SerializeField] protected WhiteboardController whiteboardControllerBox;
        [SerializeField] protected List<Image> theoryImages; // ordered same as the experiment variants!
        [Header("order line charts the same as the experiment variant enum!")]
        [SerializeField] protected List<LineChart> lineCharts;
        [SerializeField] protected GaugeChart progressChart;
        [SerializeField] protected GameObject questManagerLabObject;
        [Header("order quest manager objects the same as the experiment variant enum!")]
        [SerializeField] protected List<GameObject> questManagerVariantObjects;

        protected bool isVrVersion;

        protected int _freedMoleculeCounter = 0;
        protected int _moleculesToFree = 4;
        protected List<Vector3> _platSpawnPoints = new List<Vector3>();
        protected List<Vector3> _activePlatSpawnPoints = new List<Vector3>();
        protected List<Vector3> _coSpawnPoints = new List<Vector3>();
        protected List<Vector3> _oSpawnPoints = new List<Vector3>();
        protected List<Molecule> _activeMolecules = new List<Molecule>();
        protected CatalystSurface _catalystSurface;

        protected float _currentTurnOverRate = 0.0f;
        protected bool _doStepWiseSimulation = false;
        protected bool _doInteractiveSimulation = true;

        protected bool _resetPlayer = false;

        protected System.Action onReactionStart;

        protected float _minXValLocal = 0.0f;
        protected float _maxXValLocal = 0.0f;
        protected float _minZValLocal = 0.0f;
        protected float _maxZValLocal = 0.0f;

        protected List<List<Serie>> _graphSeriesList = new List<List<Serie>>();

        protected static readonly Regex WhiteSpaces = new Regex(@"\s+");

        //public const float FixedMoleculeYDist = 0.28f - 0.075f;
        public const float PlatinumScale = 0.14f;

        public static bool DoStepWiseSimulation = false;
        public static ExperimentStages CurrentExperimentStage = ExperimentStages.Init;
        public static CatalystVariation ExperimentVariation = CatalystVariation.LangmuirHinshelwood;

        // plane above surface where molecules can be spawned, and move
        public static float MinXCoord = 0.0f;
        public static float MaxXCoord = 0.0f;
        public static float MaxZCoord = 0.0f;
        public static float MinZCoord = 0.0f;
        // height above surface max and min coordinates
        public static float MinYCoord = 0.0f;
        public static float MaxYCoord = 0.0f;

        public bool AreHinshelwoodMoleculesFreed => _freedMoleculeCounter == _moleculesToFree;

        private TextMeshProUGUI _addO2ButtonText;
        private TextMeshProUGUI _addCOButtonText;
        private TextMeshProUGUI _nextStepButtonText;
        private TextMeshProUGUI _interactiveToggleLabel;
        private TextMeshProUGUI _stepWiseToggleLabel;
        private TMP_Dropdown _variantDropdown;
        private TextMeshProUGUI _simulationParametersPanelTitle;
        private TextMeshProUGUI _interactionPanelTitle;
        private TextMeshProUGUI _optionsPanelTitle;
        private TextMeshProUGUI _turnOverFrequencyPanelTitle;
        private TextMeshProUGUI _variationLabel;
        private TextMeshProUGUI _stepWiseSelectionLabel;
        private TextMeshProUGUI _interactiveSimulationLabel;
        private TextMeshProUGUI _temperatureLabel;
        private TextMeshProUGUI _partialPressureLabel;

        private void Awake()
        {
            if (temperature != null && string.IsNullOrEmpty(temperature.assessmentName))
                temperature.assessmentName = "temperature";
            if (partialPressure != null && string.IsNullOrEmpty(partialPressure.assessmentName))
                partialPressure.assessmentName = "partial_pressure";

            var coordFile = Resources.Load<TextAsset>("SurfaceData/Pt-111");
            FillSpawnPoints(coordFile);
            coordFile = Resources.Load<TextAsset>("SurfaceData/Co3O4_111");
            FillSpawnPoints(coordFile);
            
            var surfaceCoords = Resources.Load<TextAsset>("SurfaceData/Pt-111-active_surface");
            FillActiveSurfaceSpawnPoints(surfaceCoords);
        }

        protected virtual void Start()
        {
            catalystReactionBoxGameObject.SetActive(false);

            catalystReactor.OnReactorFilled.AddListener(StartExperiment);
            foreach (var chart in lineCharts)
            {
                chart.gameObject.SetActive(false);
                _graphSeriesList.Add(new List<Serie>(chart.series.list));
            }
            progressChart.gameObject.SetActive(false);
            progressChart.series.list[0].data[0].data[1] = 0.0f;

            foreach (var img in theoryImages)
            {
                img.gameObject.SetActive(false);
            }

            foreach (var questManagerObject in questManagerVariantObjects)
            {
                questManagerObject.SetActive(false);
            }

            InitLanguageDependentUIElements();

            if (LanguageManager.Instance)
                LanguageManager.Instance.OnLanguageChanged.AddListener(_ => UpdateLanguageDependentUI());

            UpdateLanguageDependentUI();

            ResetObject();
        }

        private void InitLanguageDependentUIElements()
        {
            foreach (var btn in Resources.FindObjectsOfTypeAll<Button>())
            {
                if (!btn.gameObject.scene.isLoaded) continue;
                if (btn.gameObject.name == "AddO2Button")
                    _addO2ButtonText = btn.GetComponentInChildren<TextMeshProUGUI>();
                else if (btn.gameObject.name == "AddCOButton")
                    _addCOButtonText = btn.GetComponentInChildren<TextMeshProUGUI>();
                else if (btn.gameObject.name == "NextStepButton")
                    _nextStepButtonText = btn.GetComponentInChildren<TextMeshProUGUI>();
            }

            foreach (var toggle in Resources.FindObjectsOfTypeAll<Toggle>())
            {
                if (!toggle.gameObject.scene.isLoaded) continue;
                if (toggle.gameObject.name == "InteractiveToggle")
                {
                    var tmps = toggle.GetComponentsInChildren<TextMeshProUGUI>();
                    foreach (var tmp in tmps)
                    {
                        if (tmp != interactiveSimulationText)
                        {
                            _interactiveToggleLabel = tmp;
                            break;
                        }
                    }
                }
                else if (toggle.gameObject.name == "StepWiseToggle")
                {
                    var tmps = toggle.GetComponentsInChildren<TextMeshProUGUI>();
                    foreach (var tmp in tmps)
                    {
                        if (tmp != stepWiseEnableText)
                        {
                            _stepWiseToggleLabel = tmp;
                            break;
                        }
                    }
                }
            }

            foreach (var dd in Resources.FindObjectsOfTypeAll<TMP_Dropdown>())
            {
                if (dd.gameObject.scene.isLoaded)
                {
                    _variantDropdown = dd;
                    break;
                }
            }

            foreach (var tmp in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
            {
                if (!tmp.gameObject.scene.isLoaded) continue;

                string objName = tmp.gameObject.name.Trim();
                string currentText = tmp.text != null ? tmp.text.Trim() : "";

                if (objName == "VariationText" || currentText.StartsWith("Variation"))
                    _variationLabel = tmp;
                else if (objName == "StepWiseSelectionText" || currentText.StartsWith("Enable Step Wise"))
                    _stepWiseSelectionLabel = tmp;
                else if (objName == "InteractiveSimulationText" || currentText.StartsWith("Enable Interactive"))
                    _interactiveSimulationLabel = tmp;
                else if (objName == "TemperatureText" || currentText.StartsWith("Temperature ("))
                    _temperatureLabel = tmp;
                else if (objName == "PartialPressureText" || currentText.StartsWith("Partial Pressure"))
                    _partialPressureLabel = tmp;
                else if (currentText.StartsWith("Simulation Parameters"))
                    _simulationParametersPanelTitle = tmp;
                else if (currentText.StartsWith("Interaction"))
                    _interactionPanelTitle = tmp;
                else if (currentText.StartsWith("Options"))
                    _optionsPanelTitle = tmp;
                else if (currentText.StartsWith("Turn over Frequency"))
                    _turnOverFrequencyPanelTitle = tmp;
                else
                {
                    var parent = tmp.transform.parent;
                    if (parent != null)
                    {
                        string parentName = parent.gameObject.name.Trim();
                        if (parentName.Equals("Titel", StringComparison.OrdinalIgnoreCase) ||
                            parentName.Equals("Title", StringComparison.OrdinalIgnoreCase) ||
                            parentName.Equals("VariantOptionsTitle", StringComparison.OrdinalIgnoreCase) ||
                            parent.GetSiblingIndex() == 0)
                        {
                            var grandParent = parent.parent;
                            if (grandParent != null)
                            {
                                string grandParentName = grandParent.gameObject.name.Trim();
                                if (grandParentName == "SimulationParametersPanel")
                                    _simulationParametersPanelTitle = tmp;
                                else if (grandParentName == "SpawnMoleculesPanel")
                                    _interactionPanelTitle = tmp;
                                else if (grandParentName == "OptionsPanel")
                                    _optionsPanelTitle = tmp;
                                else if (grandParentName == "TurnOverFrequencyPanel")
                                    _turnOverFrequencyPanelTitle = tmp;
                            }
                        }
                    }
                }
            }

            if (!_simulationParametersPanelTitle)
                _simulationParametersPanelTitle = FindPanelTitle("SimulationParametersPanel");
            if (!_interactionPanelTitle)
                _interactionPanelTitle = FindPanelTitle("SpawnMoleculesPanel");
            if (!_optionsPanelTitle)
                _optionsPanelTitle = FindPanelTitle("OptionsPanel ") ?? FindPanelTitle("OptionsPanel");
            if (!_turnOverFrequencyPanelTitle)
                _turnOverFrequencyPanelTitle = FindPanelTitle("TurnOverFrequencyPanel");
        }

        private static TextMeshProUGUI FindPanelTitle(string panelName)
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (!go.scene.isLoaded) continue;
                if (go.name.Trim() == panelName.Trim())
                {
                    if (go.transform.childCount > 0)
                    {
                        var titleChild = go.transform.GetChild(0);
                        var tmp = titleChild.GetComponentInChildren<TextMeshProUGUI>(true);
                        if (tmp != null) return tmp;
                    }
                    var allTmps = go.GetComponentsInChildren<TextMeshProUGUI>(true);
                    if (allTmps.Length > 0) return allTmps[0];
                }
            }
            return null;
        }

        /// <summary>Re-applies all language-sensitive UI texts. Called on Start and on every language change.</summary>
        private void UpdateLanguageDependentUI()
        {
            var lm = LanguageManager.Instance;
            if (lm == null) return;

            if (stepWiseEnableText)
                stepWiseEnableText.text = lm.GetString(_doStepWiseSimulation ? "catalyst_enabled" : "catalyst_disabled");

            if (interactiveSimulationText)
                interactiveSimulationText.text = lm.GetString(_doInteractiveSimulation ? "catalyst_enabled" : "catalyst_disabled");

            if (currentStepText && currentStepText.gameObject.activeSelf)
                currentStepText.text = lm.GetString(CurrentExperimentStage.ToString());

            if (_addO2ButtonText)
                _addO2ButtonText.text = lm.GetString("add_O2");

            if (_addCOButtonText)
                _addCOButtonText.text = lm.GetString("add_CO");

            if (_nextStepButtonText)
                _nextStepButtonText.text = lm.GetString("next_step");

            if (_interactiveToggleLabel)
                _interactiveToggleLabel.text = lm.GetString("interactive_mode");

            if (_stepWiseToggleLabel)
                _stepWiseToggleLabel.text = lm.GetString("step_wise_mode");

            if (_stepWiseSelectionLabel)
                _stepWiseSelectionLabel.text = lm.GetString("enable_step_wise_simulation");

            if (_interactiveSimulationLabel)
                _interactiveSimulationLabel.text = lm.GetString("enable_interactive_simulation");

            if (_variationLabel)
                _variationLabel.text = lm.GetString("variation");

            if (_temperatureLabel)
                _temperatureLabel.text = lm.GetString("temperature_celsius");

            if (_partialPressureLabel)
                _partialPressureLabel.text = lm.GetString("partial_pressure");

            if (_simulationParametersPanelTitle)
                _simulationParametersPanelTitle.text = lm.GetString("simulation_parameters");

            if (_interactionPanelTitle)
                _interactionPanelTitle.text = lm.GetString("interaction");

            if (_optionsPanelTitle)
                _optionsPanelTitle.text = lm.GetString("options");

            if (_turnOverFrequencyPanelTitle)
                _turnOverFrequencyPanelTitle.text = lm.GetString("turn_over_frequency");

            if (_variantDropdown != null && _variantDropdown.options.Count >= 3)
            {
                int currentVal = _variantDropdown.value;
                _variantDropdown.options[0].text = lm.GetString("variant_1");
                _variantDropdown.options[1].text = lm.GetString("variant_2");
                _variantDropdown.options[2].text = lm.GetString("variant_3");
                if (_variantDropdown.captionText != null)
                    _variantDropdown.captionText.text = _variantDropdown.options[currentVal].text;
                _variantDropdown.RefreshShownValue();
            }
        }

        private void StartExperiment()
        {
            if (_doInteractiveSimulation)
                HandleCatalystSurfaceSetup();
            
            DrawSimulationGraphs();
            TryEnableQuestManager();
        }

        private void OnDestroy()
        {
            catalystReactor.OnReactorFilled.RemoveListener(StartExperiment);
            catalystBoxMaterial.color = Color.black;
        }
        
        /**
         * Fill platin, cobalt, and O spawn point lists.
         * <param name="coordFile"> CSV file with coordinates </param>
         */
        private void FillSpawnPoints(TextAsset coordFile)
        {
            string[] lines = coordFile.text.Split('\n');
            foreach (var line in lines)
            {
                string trimmedLine = line.TrimStart(); // O entry have a leading whitespace
                string[] lineValues = WhiteSpaces.Replace(trimmedLine, ",").Split(',');
                if (lineValues.Length >= 4)
                {
                    Vector3 spawnPoint = new Vector3(
                        float.Parse(lineValues[1], CultureInfo.InvariantCulture.NumberFormat),
                        float.Parse(lineValues[2], CultureInfo.InvariantCulture.NumberFormat),
                        float.Parse(lineValues[3], CultureInfo.InvariantCulture.NumberFormat)
                    );

                    if (lineValues[0].Equals("Pt"))
                    {
                        _platSpawnPoints.Add(spawnPoint);
                    }
                    else if (lineValues[0].Equals("Co"))
                    {
                        _coSpawnPoints.Add(spawnPoint);
                    }
                    else if (lineValues[0].Equals("O"))
                    {
                        _oSpawnPoints.Add(spawnPoint);
                    }
                }
            }
        }

        private void FillActiveSurfaceSpawnPoints(TextAsset coordFile)
        {
            string[] lines = coordFile.text.Split('\n');
            foreach (var line in lines)
            {
                string trimmedLine = line.TrimStart(); // O entry have a leading whitespace
                string[] lineValues = WhiteSpaces.Replace(trimmedLine, ",").Split(',');
                if (lineValues.Length >= 4)
                {
                    Vector3 spawnPoint = new Vector3(
                        float.Parse(lineValues[1], CultureInfo.InvariantCulture.NumberFormat),
                        float.Parse(lineValues[2], CultureInfo.InvariantCulture.NumberFormat),
                        float.Parse(lineValues[3], CultureInfo.InvariantCulture.NumberFormat)
                    );

                    if (lineValues[0].Equals("Pt"))
                    {
                        _activePlatSpawnPoints.Add(spawnPoint);
                    }
                }
            }
        }

        private void HandleCatalystSurfaceSetup()
        {
            catalystReactionBoxGameObject.SetActive(true);
            player.transform.position = catalystReactionBoxPlayerSpawnTransform.position;
            _resetPlayer = true;
            SpawnCatalystSurfaceObject();
        }

        /**
         * Spawns the catalyst reaction surface and call the setup coordinates method for the
         * selected variant.
         */
        private void SpawnCatalystSurfaceObject()
        {
            EnsureCleanSurface();

            _catalystSurface = Instantiate(catalystSurfacePrefab, catalystSurfaceSpawnTransform);
            if (ExperimentVariation.Equals(CatalystVariation.LangmuirHinshelwood))
            {
                _catalystSurface.SetupCoordsLangmuir(_platSpawnPoints,_activePlatSpawnPoints,list =>
                    {
                        _activeMolecules = list;
                        foreach (var molecule in _activeMolecules)
                        {
                            onReactionStart += molecule.ReactionStart;
                            if (molecule.Type == MoleculeType.Pt) continue;
                            molecule.TemperatureChanged(temperature);
                            molecule.PressureChanged(partialPressure);
                            temperature.onValueChanged.AddListener(molecule.TemperatureChanged);
                            partialPressure.onValueChanged.AddListener(molecule.PressureChanged);
                        }
                        SetMovementCoordinateMinMax();
                        SpawnReactionMaterial(true, true);
                    },
                    OnMoleculeFreed);
            }
            else if (ExperimentVariation.Equals(CatalystVariation.MarsVanKrevelen))
            {
                _catalystSurface.SetupCoordsKrevelen(_coSpawnPoints, _oSpawnPoints, list =>
                    {
                        _activeMolecules = list;
                        foreach (var molecule in _activeMolecules)
                        {
                            onReactionStart += molecule.ReactionStart;
                            if (molecule.Type == MoleculeType.Co) continue;
                            if (molecule.Type == MoleculeType.O)
                                molecule.OnCO2Created += CreateCO2;
                            molecule.TemperatureChanged(temperature);
                            molecule.PressureChanged(partialPressure);
                            temperature.onValueChanged.AddListener(molecule.TemperatureChanged);
                            partialPressure.onValueChanged.AddListener(molecule.PressureChanged);
                        }
                        SetMovementCoordinateMinMax();
                        SpawnReactionMaterial(true, true);
                        onReactionStart?.Invoke();
                    });
            }
            else if (ExperimentVariation.Equals(CatalystVariation.EleyRideal))
            {
                _catalystSurface.SetupCoordsEley(_platSpawnPoints,_activePlatSpawnPoints,list =>
                    {
                        _activeMolecules = list;
                        foreach (var molecule in _activeMolecules)
                        {
                            onReactionStart += molecule.ReactionStart;
                            if (molecule.Type == MoleculeType.Pt) continue;
                            molecule.TemperatureChanged(temperature);
                            molecule.PressureChanged(partialPressure);
                            temperature.onValueChanged.AddListener(molecule.TemperatureChanged);
                            partialPressure.onValueChanged.AddListener(molecule.PressureChanged);
                        }
                        SetMovementCoordinateMinMax();
                        SpawnReactionMaterial(true, true);
                        onReactionStart?.Invoke();
                    });
            }
        }

        /**
         * Ensures that the catalyst surface is cleared when selecting another variant by
         * deleting all child objects from the catalyst surface spawn transform parent.
         */
        private void EnsureCleanSurface()
        {
            if (catalystSurfaceSpawnTransform.childCount == 0) return;
            
            foreach (Transform childTransform in catalystSurfaceSpawnTransform.GetChild(0).transform)
            {
                Molecule molecule = childTransform.GetComponent<Molecule>();
                if (molecule != null)
                {
                    onReactionStart -= molecule.ReactionStart;
                    // do we also need to remove OnDissociate?
                    temperature.onValueChanged.RemoveListener(molecule.TemperatureChanged);
                    partialPressure.onValueChanged.RemoveListener(molecule.PressureChanged);
                    _activeMolecules.Remove(molecule);
                    Destroy(molecule.gameObject);
                }
            }
            Destroy(catalystSurfaceSpawnTransform.GetChild(0).gameObject);

            _activeMolecules.Clear();
        }

        /**
         * Spawns reaction material (O atoms and CO molecules).
         * Called once at start. Can subsequently be called via button click but then
         * only O atoms are spawned.
         */
        private void SpawnReactionMaterial(bool spawnO2, bool spawnCO)
        {
            Transform catalystSurfaceTransform = _catalystSurface.gameObject.transform;
            if (spawnO2)
            {
                for (int i = 0; i < numberSpawnedO2Molecules; i++)
                {
                    Vector3 spawnPos = new Vector3(Random.Range(_minXValLocal, _maxXValLocal), Random.Range(0.5f, 2.0f), Random.Range(_minZValLocal, _maxZValLocal));
                    Quaternion spawnRot = Quaternion.Euler(Random.Range(-180.0f, 180.0f), Random.Range(-180.0f, 180.0f), Random.Range(-180.0f, 180.0f));
                    Molecule molecule = Instantiate(o2MoleculePrefab, catalystSurfaceTransform);
                    molecule.gameObject.transform.localPosition = spawnPos;
                    molecule.gameObject.transform.localRotation = spawnRot;
                    molecule.OnDissociate += DissociateO2;
                    molecule.State = MoleculeState.Moving;
                    if (ExperimentVariation == CatalystVariation.MarsVanKrevelen)
                        (molecule as O2Molecule)?.SetDarkMaterial();
                    onReactionStart += molecule.ReactionStart;
                    AddMoleculeToActiveList(molecule);
                }
            }

            if (spawnCO)
            {
                for (int i = 0; i < numberSpawnedCOMolecules; i++)
                {
                    Vector3 spawnPos = new Vector3(Random.Range(_minXValLocal, _maxXValLocal), Random.Range(0.5f, 2.0f), Random.Range(_minZValLocal, _maxZValLocal));
                    Quaternion spawnRot = Quaternion.Euler(Random.Range(-180.0f, 180.0f), Random.Range(-180.0f, 180.0f), Random.Range(-180.0f, 180.0f));
                    Molecule molecule = Instantiate(coMoleculePrefab, catalystSurfaceTransform);
                    molecule.ActivateDrawingCollider(true);
                    molecule.gameObject.transform.localPosition = spawnPos;
                    molecule.gameObject.transform.localRotation = spawnRot;
                    molecule.State = MoleculeState.Moving;
                    onReactionStart += molecule.ReactionStart;
                    AddMoleculeToActiveList(molecule);
                }
            }
        }

        /**
         * Called via callback from O2 molecules.
         * Removes O2 molecule and creates 2 O atoms.
         */
        private void DissociateO2(Molecule o2Molecule)
        {
            o2Molecule.OnDissociate -= DissociateO2;
            Transform parentTransform = o2Molecule.transform.parent;
            Vector3 o2Position = o2Molecule.transform.position;
            o2Molecule.ConnectedMolecule.ConnectedMolecule = null;
            RemoveMoleculeFromActiveList(o2Molecule);
            Destroy(o2Molecule.gameObject);
            List<Molecule> oMolecules = new List<Molecule>()
            {
                Instantiate(oMoleculePrefab, parentTransform),
                Instantiate(oMoleculePrefab, parentTransform)
            };

            bool alternate = false;
            foreach (Molecule molecule in oMolecules)
            {
                molecule.OnCO2Created += CreateCO2;
                molecule.State = MoleculeState.Moving;
                (molecule as OMolecule).CreateO2 += CreateO2;
                if (ExperimentVariation == CatalystVariation.MarsVanKrevelen)
                    (molecule as OMolecule)?.SetDarkMaterial();
                molecule.gameObject.transform.position = new Vector3(alternate ? o2Position.x + PlatinumScale / 3.0f : o2Position.x - PlatinumScale / 3.0f, o2Position.y - 0.07f, o2Position.z);
                AddMoleculeToActiveList(molecule);
                alternate = !alternate;
            }
        }

        /**
         * Callback that is called from CO molecules in the Langmuir method when these
         * molecules haven been removed by hand.
         * Increments a counter and starts the reaction when four molecules have been removed.
         */
        private void OnMoleculeFreed()
        {
            _freedMoleculeCounter++;
            if (_freedMoleculeCounter == _moleculesToFree)
            {
                onReactionStart?.Invoke();
            }
        }

        /**
         * Creates CO2 molecule. Called from O atoms when they are near a CO molecule that
         * they have been drawn to.
         */
        private void CreateCO2(Molecule oMolecule, Molecule coMolecule)
        {
            oMolecule.OnCO2Created -= CreateCO2;
            RemoveMoleculeFromActiveList(oMolecule);
            RemoveMoleculeFromActiveList(coMolecule);
            Transform parentTransform = coMolecule ? coMolecule.gameObject.transform.parent : oMolecule.gameObject.transform.parent;
            Vector3 coPosition = coMolecule ? coMolecule.gameObject.transform.position : oMolecule.gameObject.transform.position;
            Quaternion coRotation = coMolecule ? coMolecule.gameObject.transform.rotation : oMolecule.gameObject.transform.rotation;
            if (coMolecule)
            {
                if (coMolecule.ConnectedMolecule) // eley-rideal CO has no connected molecule
                {
                    coMolecule.ConnectedMolecule.ActivateDrawingCollider(true);
                    coMolecule.ConnectedMolecule = null;
                }
                Destroy(coMolecule.gameObject);
            }

            Destroy(oMolecule.gameObject);

            Molecule co2Molecule = Instantiate(co2MoleculePrefab, parentTransform);
            co2Molecule.gameObject.transform.position = coPosition;
            co2Molecule.gameObject.transform.rotation = coRotation;
        }

        /**
         * Create O2 molecule. Called when two O atoms are colliding.
         */
        private void CreateO2(Molecule oMolecule1, Molecule oMolecule2)
        {
            Transform parentTransform = oMolecule1.gameObject.transform.parent;
            Vector3 oPosition = oMolecule1.gameObject.transform.position;
            RemoveMoleculeFromActiveList(oMolecule1);
            RemoveMoleculeFromActiveList(oMolecule2);
            
            Destroy(oMolecule1.gameObject);
            Destroy(oMolecule2.gameObject);

            Molecule o2Molecule = Instantiate(o2MoleculePrefab, parentTransform);
            o2Molecule.gameObject.transform.position = oPosition;
            o2Molecule.OnDissociate += DissociateO2;
            o2Molecule.State = MoleculeState.Moving;
            AddMoleculeToActiveList(o2Molecule);
        }

        private void AddMoleculeToActiveList(Molecule molecule)
        {
            molecule.TemperatureChanged(temperature);
            molecule.PressureChanged(partialPressure);
            temperature.onValueChanged.AddListener(molecule.TemperatureChanged);
            partialPressure.onValueChanged.AddListener(molecule.PressureChanged);
            _activeMolecules.Add(molecule);
        }

        private void RemoveMoleculeFromActiveList(Molecule molecule)
        {
            onReactionStart -= molecule.ReactionStart;
            temperature.onValueChanged.RemoveListener(molecule.TemperatureChanged);
            partialPressure.onValueChanged.RemoveListener(molecule.PressureChanged);
            _activeMolecules.Remove(molecule);
        }

        private void UpdateTurnOverRateUI()
        {
            if (ExperimentVariation == CatalystVariation.EleyRideal)
                turnOverRateText.text = (100 * CatalystConstants.TurnOverRates[(int) ExperimentVariation][GetTemperatureIndex(temperature)][GetPartialPressureIndex(partialPressure)]).ToString(CultureInfo.InvariantCulture.NumberFormat);
            else
                turnOverRateText.text = _currentTurnOverRate.ToString(CultureInfo.InvariantCulture.NumberFormat);
        }

        private void SetMovementCoordinateMinMax()
        {
            MinXCoord = _activeMolecules.Min(molecule => molecule.gameObject.transform.position.x) + 0.4f;
            MaxXCoord = _activeMolecules.Max(molecule => molecule.gameObject.transform.position.x) - 0.4f;
            MinZCoord = _activeMolecules.Min(molecule => molecule.gameObject.transform.position.z) + 0.4f;
            MaxZCoord = _activeMolecules.Max(molecule => molecule.gameObject.transform.position.z) - 0.4f;

            MinYCoord = _activeMolecules.Min(molecule => molecule.gameObject.transform.position.y) + 0.1f;
            MaxYCoord = 4.0f;
            
            _minXValLocal = _activeMolecules.Min(molecule => molecule.gameObject.transform.localPosition.x) + 0.4f;
            _maxXValLocal = _activeMolecules.Max(molecule => molecule.gameObject.transform.localPosition.x) - 0.4f;
            _minZValLocal = _activeMolecules.Min(molecule => molecule.gameObject.transform.localPosition.z) + 0.4f;
            _maxZValLocal = _activeMolecules.Max(molecule => molecule.gameObject.transform.localPosition.z) - 0.4f;
        }

        protected virtual void SetSimulationParametersMinMax(CatalystVariation variation)
        {
            // use faster direct array access since temperature is sorted
            temperature.minValue = CatalystConstants.TemperatureStageValues[(int) variation][0] - 273.15f;
            temperature.maxValue = CatalystConstants.TemperatureStageValues[(int) variation][CatalystConstants.TemperatureStageValues[(int) variation].Length - 1] - 273.15f;
            // use min max due to eley-rideal partial pressure not being sorted
            partialPressure.minValue = CatalystConstants.PartialPressureValues[(int) variation].Min();
            partialPressure.maxValue = CatalystConstants.PartialPressureValues[(int) variation].Max();

            temperature.Value = temperature.minValue;
            partialPressure.Value = partialPressure.minValue;

            if(!isVrVersion)
            {
                temperatureView.ShowUI();
                partialPressureView.ShowUI();
            }
        }

        protected virtual void DrawSimulationGraphs()
        {
            LineChart lineChart = lineCharts[(int) ExperimentVariation];
            lineChart.gameObject.SetActive(true);
            if (_doInteractiveSimulation)
            {
                lineChart.RefreshChart();
            }
            else
            {
                lineChart.series.RemoveAll();
                StartCoroutine(CoDrawSimulationGraphs(lineChart, _graphSeriesList[(int)ExperimentVariation], 1.6f));
                progressChart.gameObject.SetActive(true);
                StartCoroutine(CoDrawProgressGraph());
            }
        }
        
        protected IEnumerator CoDrawSimulationGraphs(LineChart lineChart, List<Serie> initialSeries, float waitTime)
        {
            int serieCount = 0;
            foreach (var initialSerie in initialSeries)
            {
                Serie serie = lineChart.AddSerie(initialSerie.type, initialSerie.name, initialSerie.show);
                serie.lineType = initialSerie.lineType;
                PrivateAccessExtension.SetFieldValue(serie, "showDataDimension", initialSerie.showDataDimension);
                var serieData = initialSerie.data;
                foreach (var data in serieData)
                {
                    lineChart.AddData(serieCount, new List<float>(data.data));
                    lineChart.RefreshChart();
                    yield return new WaitForSeconds(waitTime);
                }
                serieCount++;
            }
        }

        protected IEnumerator CoDrawProgressGraph()
        {
            var waitTime = 0f;
            if (ExperimentVariation == CatalystVariation.LangmuirHinshelwood)
                waitTime = 4f * 9f * 1.6f; // 4 series * 9 data entries -> 1.6 seconds per entry
            else if (ExperimentVariation == CatalystVariation.MarsVanKrevelen)
                waitTime = 4f * 6f * 1.6f; // 4 series * 6 data entries -> 1.6 seconds per entry
            else if (ExperimentVariation == CatalystVariation.EleyRideal)
                waitTime = (5f + 6f + 3f * 7f) * 1.6f; // 5 series (1 with 5 data points, 1 with 6 data points, and 3 with 7 data points) -> 1.6 seconds per entry
            waitTime /= 360;
            var progress = 0.0f;
            while (progress < 360f)
            {
                progress += 1.0f;
                progressChart.series.list[0].data[0].data[1] = progress;
                progressChart.RefreshChart();
                yield return new WaitForSeconds(waitTime);
            }
        }
        
        private void RestoreLineGraphObjects()
        {
            for (int i = 0; i < lineCharts.Count; i++)
            {
                LineChart lineChart = lineCharts[i];
                List<Serie> initialSeries = _graphSeriesList[i];
                if (lineChart == null) return;
                lineChart.series.RemoveAll();
                for (int j = 0; j < initialSeries.Count; j++)
                {
                    Serie serie = lineChart.AddSerie(initialSeries[j].type, initialSeries[j].name, initialSeries[j].show);
                    serie.lineType = initialSeries[j].lineType;
                    PrivateAccessExtension.SetFieldValue(serie, "showDataDimension", initialSeries[j].showDataDimension);
                    var serieData = initialSeries[j].data;
                    foreach (var data in serieData)
                    {
                        lineChart.AddData(j, new List<float>(data.data));
                    }
                }
            }
        }

        private void TryEnableQuestManager()
        {
            if (isVrVersion && _doInteractiveSimulation)
            {
                questManagerVariantObjects[(int) ExperimentVariation].SetActive(true);
            }
        }

        public void StartSimulation()
        {
            Debug.Log("Start catalyst simulation");
            DoStepWiseSimulation = _doStepWiseSimulation;
            
            SetSimulationParametersMinMax(ExperimentVariation);

            if (isVrVersion)
            {
                whiteboardController.SelectLecture(0);
                whiteboardControllerBox.SelectLecture(0);
            }
            else
            {
                theoryImages[(int)ExperimentVariation].gameObject.SetActive(true);
            }
        }

        public void StopSimulation()
        {
            Debug.Log("Stop catalyst simulation");
        }

        public virtual void ResetObject()
        {
            _freedMoleculeCounter = 0;
            EnsureCleanSurface();

            catalystReactionBoxGameObject.SetActive(false);
            if (_resetPlayer)
                player.transform.position = experimentRoomPlayerSpawnTransform.position;
            _resetPlayer = false;

            StopAllCoroutines();
            RestoreLineGraphObjects();
            foreach (var chart in lineCharts)
            {
                chart.gameObject.SetActive(false);
            }
            progressChart.gameObject.SetActive(false);
            progressChart.series.list[0].data[0].data[1] = 0.0f;

            if (questManagerLabObject != null)
                questManagerLabObject.GetComponent<QuestManager>()?.ResetQuests();

            foreach (var questManagerVariantObject in questManagerVariantObjects)
            {
                questManagerVariantObject.GetComponent<QuestManager>()?.ResetQuests();
                questManagerVariantObject.SetActive(false);
            }

            foreach (var img in theoryImages)
            {
                img.gameObject.SetActive(false); 
            }

            _doStepWiseSimulation = false;
            _doInteractiveSimulation = true;
            
            catalystBoxMaterial.color = Color.black;

            ChangeExperimentVariation(0);
        }

        public void TemperatureChanged(float newTemperature)
        {
            if (!temperatureView && newTemperature != temperature.Value) // in vr scene - no QuantityView
                temperature.Value = newTemperature;

            if (catalystBoxMaterial != null)
            {
                float redVal = Mathf.Clamp(newTemperature / 2, 0.0f, 80.0f);
                Color currentColor = catalystBoxMaterial.color;
                currentColor.r = redVal / 255.0f;
                catalystBoxMaterial.color = currentColor;
            }
            // update turnover rates
            _currentTurnOverRate = CatalystConstants.TurnOverRates[(int)ExperimentVariation][GetTemperatureIndex(temperature.Value)][GetPartialPressureIndex(partialPressure.Value)];
            UpdateTurnOverRateUI();
        }

        public void PartialPressureChanged(float newPartialPressure)
        {
            if (!partialPressureView && newPartialPressure != partialPressure.Value) // in vr scene - no QuantityView
                partialPressure.Value = newPartialPressure;
            // update turnover rates
            if (pressureParticleSystem != null)
            {
                // adjust speed for newly spawned particle
                float pressureStep = partialPressure.Value / partialPressure.maxValue; // % of max
                var main = pressureParticleSystem.main;
                main.simulationSpeed = Mathf.Clamp(pressureStep * 2, 0.2f, 2.0f); // speed should go from 0.2 to 2
            }
            _currentTurnOverRate = CatalystConstants.TurnOverRates[(int)ExperimentVariation][GetTemperatureIndex(temperature.Value)][GetPartialPressureIndex(partialPressure.Value)];
            UpdateTurnOverRateUI();
        }
        
        public void ChangeExperimentVariation(int val)
        {
            ExperimentVariation = (CatalystVariation)val;
            CurrentExperimentStage = ExperimentVariation switch
            {
                CatalystVariation.LangmuirHinshelwood => CatalystStages.HinshelwoodStages[0],
                CatalystVariation.MarsVanKrevelen => CatalystStages.KrevelenStages[0],
                CatalystVariation.EleyRideal => CatalystStages.EleyStages[0],
                _ => CurrentExperimentStage
            };

            if (currentStepText.gameObject.activeSelf)
            {
                var lm = LanguageManager.Instance;
                currentStepText.text = lm != null
                    ? lm.GetString(CurrentExperimentStage.ToString())
                    : CurrentExperimentStage.ToString();
            }
            SetSimulationParametersMinMax(ExperimentVariation);
            
            if (isVrVersion)
            {
                whiteboardController.SelectLecture(0);
                whiteboardControllerBox.SelectLecture(0);
                whiteboardController.Refresh();
                whiteboardControllerBox.Refresh();
            }
        }

        public void SpawnO2ButtonClicked()
        {
            SpawnReactionMaterial(true, false);
        }

        public void SpawnCOButtonClicked()
        {
            SpawnReactionMaterial(false, true);
        }

        public void StepWiseSimulationValueChanged(bool val)
        {
            _doStepWiseSimulation = val;
            if (stepWiseEnableText)
            {
                var lm = LanguageManager.Instance;
                stepWiseEnableText.text = lm != null
                    ? lm.GetString(_doStepWiseSimulation ? "catalyst_enabled" : "catalyst_disabled")
                    : (_doStepWiseSimulation ? "enabled" : "disabled");
            }
            currentStepText.gameObject.SetActive(val);
            {
                var lm = LanguageManager.Instance;
                currentStepText.text = lm != null
                    ? lm.GetString(CurrentExperimentStage.ToString())
                    : CurrentExperimentStage.ToString();
            }
        }

        public void NextStepButtonClicked()
        {
            CurrentExperimentStage = ExperimentVariation switch
            {
                CatalystVariation.LangmuirHinshelwood =>
                    CurrentExperimentStage == CatalystStages.HinshelwoodStages.Last()
                        ? CatalystStages.HinshelwoodStages[1]
                        : CatalystStages.HinshelwoodStages[Array.IndexOf(CatalystStages.HinshelwoodStages, CurrentExperimentStage) + 1],

                CatalystVariation.MarsVanKrevelen => CurrentExperimentStage == CatalystStages.KrevelenStages.Last()
                    ? CatalystStages.KrevelenStages[1]
                    : CatalystStages.KrevelenStages[Array.IndexOf(CatalystStages.KrevelenStages, CurrentExperimentStage) + 1],

                CatalystVariation.EleyRideal => CurrentExperimentStage == CatalystStages.EleyStages.Last()
                    ? CatalystStages.EleyStages[1]
                    : CatalystStages.EleyStages[Array.IndexOf(CatalystStages.EleyStages, CurrentExperimentStage) + 1],

                _ => CurrentExperimentStage
            };

            {
                var lm = LanguageManager.Instance;
                currentStepText.text = lm != null
                    ? lm.GetString(CurrentExperimentStage.ToString())
                    : CurrentExperimentStage.ToString();
            }
        }

        public void InteractiveSimulationValueChanged(bool val)
        {
            _doInteractiveSimulation = val;
            if (interactiveSimulationText)
            {
                var lm = LanguageManager.Instance;
                interactiveSimulationText.text = lm != null
                    ? lm.GetString(_doInteractiveSimulation ? "catalyst_enabled" : "catalyst_disabled")
                    : (_doInteractiveSimulation ? "enabled" : "disabled");
            }
        }

        private static int GetTemperatureIndex(float temperatureValue)
        {
            // add 273.16 instead of 273.15 to always get at least the first element index
            int idx = Array.IndexOf(CatalystConstants.TemperatureStageValues[(int)ExperimentVariation], CatalystConstants.TemperatureStageValues[(int)ExperimentVariation]
                .TakeWhile(num => num <= temperatureValue + 273.16f).LastOrDefault());
            if (idx < 0)
                idx = 0;

            CatalystConstants.EleyTemperatureValue = temperatureValue;
            return idx;
        }

        private static int GetPartialPressureIndex(float partialPressureValue)
        {
            int idx = 0;
            if (ExperimentVariation == CatalystVariation.EleyRideal)
            {
                int tempStage = GetTemperatureIndex(CatalystConstants.EleyTemperatureValue);
                int pressureValsPerTemp = CatalystConstants.PartialPressureValues[(int) ExperimentVariation].Length /
                                          CatalystConstants.TemperatureStageValues[(int) ExperimentVariation].Length;
                // get offset into the pressure array row
                // stage * pressure vals per temp = first of correct row
                int offsetIntoPressureArray = tempStage * pressureValsPerTemp;

                // get slice of array for the correct temperature row with 7 values
                var arraySlice = new ArraySegment<float>(CatalystConstants.PartialPressureValues[(int) ExperimentVariation],
                    offsetIntoPressureArray, pressureValsPerTemp).ToArray();
                idx = Array.IndexOf(arraySlice, arraySlice.OrderBy(num => num).TakeWhile(num => num <= partialPressureValue + 0.00001f).LastOrDefault());
            }
            else 
                idx = Array.IndexOf(CatalystConstants.PartialPressureValues[(int)ExperimentVariation], CatalystConstants.PartialPressureValues[(int)ExperimentVariation].TakeWhile(num => num <= partialPressureValue + 0.00001f).LastOrDefault());
            if (idx < 0)
                idx = 0;
            return idx;
        }

        public static float GetTurnOverFrequency(float temperature, float partialPressure)
        {
            if (ExperimentVariation == CatalystVariation.EleyRideal)
                return 100 * CatalystConstants.TurnOverRates[(int) ExperimentVariation][GetTemperatureIndex(temperature)][GetPartialPressureIndex(partialPressure)];
            return CatalystConstants.TurnOverRates[(int)ExperimentVariation][GetTemperatureIndex(temperature)][GetPartialPressureIndex(partialPressure)];
        }
    }
}