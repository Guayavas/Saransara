using System;
using System.Collections.Generic;
using UnityEngine;

namespace HablaConmigo.Core
{
    [Serializable]
    public class HubModuleDefinition
    {
        public ActivityModuleId id;
        public string title;
        public string subtitle;
        public string sceneName;
        public Color cardColor = new Color(0.290f, 0.565f, 0.886f, 1f); // #4A90E2
        public Sprite iconSprite;
        public bool enabledInCurrentVersion = true;
        public bool isImplemented;
    }

    [CreateAssetMenu(fileName = "HubModuleCatalog", menuName = "HablaConmigo/Hub Module Catalog")]
    public class HubModuleCatalogSO : ScriptableObject
    {
        public List<HubModuleDefinition> modules = new List<HubModuleDefinition>();

        public List<HubModuleDefinition> GetEnabledModules()
        {
            var result = new List<HubModuleDefinition>();
            if (modules == null) return result;

            for (int i = 0; i < modules.Count; i++)
            {
                var module = modules[i];
                if (module != null && module.enabledInCurrentVersion)
                {
                    result.Add(module);
                }
            }

            return result;
        }
    }
}
