using UnityEngine;
using UnityEngine.SceneManagement;

namespace HablaConmigo.Core
{
    public static class SceneRouter
    {
        public static string CaregiverReturnScene { get; private set; } = SceneNames.ProfileSelect;

        public static void SetCaregiverReturnScene(string sceneName)
        {
            CaregiverReturnScene = string.IsNullOrWhiteSpace(sceneName) ? SceneNames.ProfileSelect : sceneName;
        }

        public static bool CanLoad(string sceneName)
        {
            return !string.IsNullOrWhiteSpace(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
        }

        public static bool TryLoad(string sceneName)
        {
            if (!CanLoad(sceneName))
            {
                Debug.LogWarning($"[SceneRouter] La escena '{sceneName}' no está en Build Settings.");
                return false;
            }

            SceneManager.LoadScene(sceneName);
            return true;
        }

        public static bool GoToProfileSelect() => TryLoad(SceneNames.ProfileSelect);
        public static bool GoToKidHub() => TryLoad(SceneNames.KidHub);
        public static bool GoToActivityCards() => TryLoad(SceneNames.ActivityCards);
        public static bool GoToActivityMagicBox() => TryLoad(SceneNames.ActivityMagicBox);
        public static bool GoToActivityBuildAction() => TryLoad(SceneNames.ActivityBuildAction);
        public static bool GoToActivityStories() => TryLoad(SceneNames.ActivityStories);
        public static bool GoToCaregiverPanel() => TryLoad(SceneNames.CaregiverPanel);

        public static bool GoToCaregiverPanel(string returnScene)
        {
            SetCaregiverReturnScene(returnScene);
            return TryLoad(SceneNames.CaregiverPanel);
        }

        public static bool ReturnFromCaregiverPanel()
        {
            if (!string.IsNullOrWhiteSpace(CaregiverReturnScene) && CanLoad(CaregiverReturnScene))
            {
                return TryLoad(CaregiverReturnScene);
            }
            return GoToProfileSelect();
        }
    }
}
