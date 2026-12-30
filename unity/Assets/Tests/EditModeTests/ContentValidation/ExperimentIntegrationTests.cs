using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Schema;
using GEAR.Localization;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tests.EditModeTests.ContentValidation
{
    public class ExperimentIntegrationTests
    {
        const string ManagerPath = "Assets/Maroon/GlobalEntities/Management/SceneManager/SceneManager.prefab";

        [TestCase("AcousticResonance.pc")]
        [TestCase("MilkProteinStudio.pc")]
        [TestCase("MilkProteinStudio.vr")]
        [TestCase("Polarization.pc")]
        [TestCase("Polarization.vr")]
        [TestCase("ConvexHull3D.pc")]
        public void MenuEntryOpensAnEnabledScene(string sceneName)
        {
            var manager = AssetDatabase.LoadAssetAtPath<GameObject>(ManagerPath);
            var component = manager.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "SceneManager");
            using var data = new SerializedObject(component);
            var categories = data.FindProperty("_sceneCategories");
            var paths = new List<string>();
            for (int i = 0; i < categories.arraySize; i++)
            {
                var category = categories.GetArrayElementAtIndex(i);
                if (category.FindPropertyRelative("hiddenCategory").boolValue) continue;
                var scenes = category.FindPropertyRelative("scenes");
                for (int j = 0; j < scenes.arraySize; j++)
                {
                    var entry = scenes.GetArrayElementAtIndex(j);
                    if (entry.FindPropertyRelative("unitySceneName").stringValue != sceneName) continue;
                    bool vr = sceneName.EndsWith(".vr");
                    Assert.AreEqual(vr, entry.FindPropertyRelative("isVirtualRealityScene").boolValue);
                    Assert.AreEqual(vr ? 1 : 0, category.FindPropertyRelative("sceneTypeInThisCategory").intValue);
                    var scene = entry.FindPropertyRelative("unitySceneAsset").objectReferenceValue;
                    string path = AssetDatabase.GetAssetPath(scene);
                    Assert.AreEqual("Assets/" + entry.FindPropertyRelative("unityScenePath").stringValue + ".unity", path);
                    paths.Add(path);
                }
            }

            Assert.AreEqual(1, paths.Count);
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == paths[0]));
            string experiment = Path.GetFileNameWithoutExtension(sceneName);
            var block = Resources.Load<GameObject>(experiment + ".laboratoryblock");
            Assert.IsNotNull(block);
            Assert.IsTrue(AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(block)).Contains(paths[0]));

            // XCharts uses scene-wide lookups that cannot find objects in preview scenes.
            var sceneUnderTest = EditorSceneManager.OpenScene(paths[0], OpenSceneMode.Additive);
            try
            {
                Assert.Greater(sceneUnderTest.rootCount, 0);
                foreach (var root in sceneUnderTest.GetRootGameObjects())
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    Assert.Zero(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject), child.name);
            }
            finally
            {
                EditorSceneManager.CloseScene(sceneUnderTest, true);
            }
        }

        [Test]
        public void ExperimentNamesAndPromptsHaveThreeLanguages()
        {
            var schema = Resources.Load<TextAsset>("mlgSchema");
            var schemas = new XmlSchemaSet();
            using (var reader = XmlReader.Create(new StringReader(schema.text)))
                schemas.Add(null, reader);

            var keys = new HashSet<string>();
            var languages = new[] { SystemLanguage.English, SystemLanguage.German, SystemLanguage.Ukrainian };
            foreach (var file in Resources.LoadAll<TextAsset>("MLG").Concat(Resources.LoadAll<TextAsset>("mlg")).Distinct())
            {
                var strings = LanguageManager.LoadMlgFile(file, schemas, out bool error);
                Assert.IsFalse(error, file.name);
                foreach (var item in strings)
                {
                    keys.Add(item.Key);
                    foreach (var language in languages)
                        Assert.IsTrue(item.Value.Values.TryGetValue(language, out var value)
                            && !string.IsNullOrWhiteSpace(value), $"{file.name} / {item.Key} / {language}");
                }
            }

            foreach (string name in new[] { "AcousticResonance", "MilkProteinStudio", "Polarization", "ConvexHull3D" })
            {
                Assert.Contains(name, keys.ToList());
                Assert.Contains("Enter" + name + "Experiment", keys.ToList());
                Assert.Contains("Description " + name, keys.ToList());
            }
        }
    }
}
