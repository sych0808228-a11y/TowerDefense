using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace TowerDefense.EditorTools
{
    /// <summary>
    /// Работает только в редакторе Unity (папка Editor не попадает в готовую игру).
    /// При открытии проекта создаёт пустую сцену Assets/Scenes/Main.unity и добавляет её в список сборки.
    /// Сама игра собирается из кода (см. GameManager.CreateOnStartup), поэтому сцене не нужны объекты.
    /// </summary>
    [InitializeOnLoad]
    public static class SceneSetup
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        static SceneSetup()
        {
            EditorApplication.delayCall += EnsureScene;
        }

        [MenuItem("Tower Defense/Создать сцену и настроить сборку")]
        public static void EnsureScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }

            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            if (buildScenes.Length == 0 || buildScenes[0].path != ScenePath)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            // Если открыта безымянная пустая сцена — открываем нашу
            var active = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty)
                EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
