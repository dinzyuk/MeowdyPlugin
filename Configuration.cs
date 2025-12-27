using Dalamud.Configuration;
using Dalamud.Plugin;
using System;

namespace MeowdyPlugin
{
    [Serializable]
    public class Configuration : IPluginConfiguration
    {
        public int Version { get; set; } = 0;

        public bool Enabled { get; set; } = true;

        // You can add more settings here, like:
        // public float ImageScale { get; set; } = 1.0f;
        // public float DisplayDuration { get; set; } = 2.0f;
        // public string CustomImagePath { get; set; } = "";

        [NonSerialized]
        private IDalamudPluginInterface? pluginInterface;

        public void Initialize(IDalamudPluginInterface pluginInterface)
        {
            this.pluginInterface = pluginInterface;
        }

        public void Save()
        {
            this.pluginInterface!.SavePluginConfig(this);
        }
    }
}
