using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using System;

namespace MeowdyPlugin
{
    public sealed class MeowdyPlugin : IDalamudPlugin
    {
        public string Name => "Meowdy Plugin";
        private const string CommandName = "/meowdy";

        [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
        [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
        [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
        [PluginService] internal static ITextureProvider TextureProvider { get; private set; } = null!;
        [PluginService] internal static INotificationManager NotificationManager { get; private set; } = null!;
        
        public Configuration Configuration { get; init; }
        public WindowSystem WindowSystem = new("MeowdyPlugin");
        private ImageWindow ImageWindow { get; init; }

        public MeowdyPlugin()
        {
            this.Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
            this.Configuration.Initialize(PluginInterface);

            ImageWindow = new ImageWindow(this);
            WindowSystem.AddWindow(ImageWindow);

            CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
            {
                HelpMessage = "Toggle Meowdy plugin settings"
            });

            PluginInterface.UiBuilder.Draw += DrawUI;
            ChatGui.ChatMessage += OnChatMessage;
        }

        public void Dispose()
        {
            this.WindowSystem.RemoveAllWindows();
            ImageWindow.Dispose();
            CommandManager.RemoveHandler(CommandName);
            ChatGui.ChatMessage -= OnChatMessage;
            PluginInterface.UiBuilder.Draw -= DrawUI;
        }

        private void OnCommand(string command, string args)
        {
            // Trigger the image display
            ImageWindow.Show();
        }

        private void OnChatMessage(XivChatType type, int timestamp, ref SeString sender, ref SeString message, ref bool isHandled)
        {
            var messageText = message.TextValue;
            
            // Check if message contains "Meowdy" (case insensitive)
            if (messageText.Contains("Meowdy", StringComparison.OrdinalIgnoreCase))
            {
                ImageWindow.Show();
            }
        }

        private void DrawUI()
        {
            this.WindowSystem.Draw();
        }
    }
}
