using GasSafari.QA;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace GasSafari.Editor
{
    public static class PerformanceSweepMenu
    {
        [MenuItem("Gas Safari/QA/Medir rendimiento (M9-03)", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Gas Safari/QA/Medir rendimiento (M9-03)")]
        private static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(MenuSceneBuilder.SCENE_PATH);
            MenuScreenshots.SetGameViewSize(1920, 1080);
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            SessionState.SetBool(PerformanceSweep.EditorFlag, true);
            EditorApplication.isPlaying = true;
        }
    }
}
