using System;
using System.Numerics;
using System.IO;
using Dalamud.Interface.Windowing;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Internal;
using Dalamud.Bindings.ImGui;
using ImGui = Dalamud.Bindings.ImGui.ImGui;

namespace MeowdyPlugin
{
    public class ImageWindow : Window, IDisposable
    {
        private MeowdyPlugin Plugin;
        private float opacity = 0f;
        private float displayTimer = 0f;
        private bool isShowing = false;
        private const float FADE_IN_DURATION = 0.3f;
        private const float DISPLAY_DURATION = 2.0f;
        private const float FADE_OUT_DURATION = 0.5f;
        private DateTime lastFrameTime;

        private ISharedImmediateTexture? sharedTexture = null;
        private Vector2 imageSize = new Vector2(400, 400); // Default size, will be updated based on actual image
        private bool imageSizeSet = false; // Track if we've set the size from the actual image

        public ImageWindow(MeowdyPlugin plugin) : base(
            "Meowdy Image", 
            ImGuiWindowFlags.NoDecoration | 
            ImGuiWindowFlags.NoBackground | 
            ImGuiWindowFlags.NoMove | 
            ImGuiWindowFlags.NoInputs | 
            ImGuiWindowFlags.NoSavedSettings |
            ImGuiWindowFlags.NoFocusOnAppearing)
        {
            this.Plugin = plugin;
            this.IsOpen = false;
            lastFrameTime = DateTime.Now;
            
            // Load the image from the plugin directory
            LoadImage();
            
            // Set size based on loaded image or use default
            this.Size = imageSize;
            this.SizeCondition = ImGuiCond.Always;
            
            // Center the window on screen
            var viewport = ImGui.GetMainViewport();
            this.Position = new Vector2(
                (viewport.Size.X - imageSize.X) / 2,
                (viewport.Size.Y - imageSize.Y) / 2
            );
            this.PositionCondition = ImGuiCond.Always;
        }

        private void LoadImage()
        {
            try
            {
                // Get the plugin directory path
                var pluginDir = MeowdyPlugin.PluginInterface.AssemblyLocation.Directory?.FullName;
                if (pluginDir == null) return;

                // Look for meowdy.png in the plugin directory
                var imagePath = Path.Combine(pluginDir, "meowdy.png");
                
                if (File.Exists(imagePath))
                {
                    // Load the image using Dalamud's texture provider
                    // Just store the shared texture, don't access the wrap yet
                    sharedTexture = MeowdyPlugin.TextureProvider.GetFromFile(imagePath);
                    
                    // We'll get the wrap and dimensions in the Draw method on the main thread
                }
            }
            catch
            {
                // Silently fail and use placeholder
            }
        }

        public void Show()
        {
            isShowing = true;
            displayTimer = 0f;
            opacity = 0f;
            this.IsOpen = true;
            lastFrameTime = DateTime.Now;
        }

        public override void Draw()
        {
            if (!isShowing) return;

            // Calculate delta time
            var now = DateTime.Now;
            float deltaTime = (float)(now - lastFrameTime).TotalSeconds;
            lastFrameTime = now;

            displayTimer += deltaTime;

            // Calculate opacity based on current phase
            if (displayTimer < FADE_IN_DURATION)
            {
                // Fade in
                opacity = displayTimer / FADE_IN_DURATION;
            }
            else if (displayTimer < FADE_IN_DURATION + DISPLAY_DURATION)
            {
                // Full display
                opacity = 1.0f;
            }
            else if (displayTimer < FADE_IN_DURATION + DISPLAY_DURATION + FADE_OUT_DURATION)
            {
                // Fade out
                float fadeOutProgress = (displayTimer - FADE_IN_DURATION - DISPLAY_DURATION) / FADE_OUT_DURATION;
                opacity = 1.0f - fadeOutProgress;
            }
            else
            {
                // Animation complete
                isShowing = false;
                this.IsOpen = false;
                opacity = 0f;
                return;
            }

            // Draw the image with current opacity
            var drawList = ImGui.GetWindowDrawList();
            var windowPos = ImGui.GetWindowPos();
            
            // Debug logging
            var debugPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "meowdy_draw_debug.txt");
            
            if (sharedTexture != null)
            {
                try
                {
                    File.AppendAllText(debugPath, $"[{DateTime.Now:HH:mm:ss}] Texture is not null\n");
                    
                    // Get the texture wrap for drawing
                    var wrap = sharedTexture.GetWrapOrDefault();
                    File.AppendAllText(debugPath, $"[{DateTime.Now:HH:mm:ss}] Wrap: {wrap != null}\n");
                    
                    if (wrap != null)
                    {
                        // Set image size from texture on first draw (must be on main thread)
                        if (!imageSizeSet)
                        {
                            imageSize = new Vector2(wrap.Width, wrap.Height);
                            File.AppendAllText(debugPath, $"[{DateTime.Now:HH:mm:ss}] Image size: {imageSize.X}x{imageSize.Y}\n");
                            
                            // Scale down if image is too large
                            float maxSize = 600f;
                            if (imageSize.X > maxSize || imageSize.Y > maxSize)
                            {
                                float scale = Math.Min(maxSize / imageSize.X, maxSize / imageSize.Y);
                                imageSize *= scale;
                                File.AppendAllText(debugPath, $"[{DateTime.Now:HH:mm:ss}] Scaled to: {imageSize.X}x{imageSize.Y}\n");
                            }
                            
                            // Update window size and position
                            this.Size = imageSize;
                            var viewport = ImGui.GetMainViewport();
                            this.Position = new Vector2(
                                (viewport.Size.X - imageSize.X) / 2,
                                (viewport.Size.Y - imageSize.Y) / 2
                            );
                            
                            imageSizeSet = true;
                        }
                        
                        File.AppendAllText(debugPath, $"[{DateTime.Now:HH:mm:ss}] About to get handle\n");
                        
                        // Get the Handle property which is already an ImTextureID
                        var handleProp = wrap.GetType().GetProperty("Handle");
                        if (handleProp != null)
                        {
                            var textureId = (ImTextureID)handleProp.GetValue(wrap)!;
                            
                            File.AppendAllText(debugPath, $"[{DateTime.Now:HH:mm:ss}] Got Handle: {textureId}\n");
                            
                            drawList.AddImage(
                                textureId, 
                                windowPos, 
                                windowPos + imageSize, 
                                Vector2.Zero, 
                                Vector2.One, 
                                ImGui.GetColorU32(new Vector4(1, 1, 1, opacity))
                            );
                            
                            File.AppendAllText(debugPath, $"[{DateTime.Now:HH:mm:ss}] Image drawn successfully!\n");
                            return; // Successfully drew texture, exit
                        }
                        else
                        {
                            File.AppendAllText(debugPath, $"[{DateTime.Now:HH:mm:ss}] Handle property not found!\n");
                        }
                    }
                }
                catch (Exception ex)
                {
                    File.AppendAllText(debugPath, $"[{DateTime.Now:HH:mm:ss}] ERROR: {ex.Message}\n");
                    // Fall through to placeholder
                }
            }
            else
            {
                File.AppendAllText(debugPath, $"[{DateTime.Now:HH:mm:ss}] Texture is null!\n");
            }
            
            // Fallback placeholder if image didn't load or failed
            File.AppendAllText(debugPath, $"[{DateTime.Now:HH:mm:ss}] Showing placeholder\n");
            
            drawList.AddRectFilled(
                windowPos, 
                windowPos + imageSize, 
                ImGui.GetColorU32(new Vector4(1.0f, 0.6f, 0.0f, opacity * 0.8f)),
                10.0f
            );

            // Draw text
            var fontSize = 48f;
            var text = "MEOWDY!";
            var textSize = ImGui.CalcTextSize(text) * (fontSize / ImGui.GetFontSize());
            var textPos = windowPos + (imageSize - textSize) / 2;
            
            drawList.AddText(
                ImGui.GetFont(),
                fontSize,
                textPos,
                ImGui.GetColorU32(new Vector4(1, 1, 1, opacity)),
                text
            );

            // Optional: Add a cat emoji or icon
            var subText = "🐱";
            var subTextSize = ImGui.CalcTextSize(subText) * 2;
            var subTextPos = windowPos + new Vector2((imageSize.X - subTextSize.X) / 2, imageSize.Y * 0.65f);
            
            drawList.AddText(
                ImGui.GetFont(),
                ImGui.GetFontSize() * 2,
                subTextPos,
                ImGui.GetColorU32(new Vector4(1, 1, 1, opacity)),
                subText
            );
        }

        public void Dispose()
        {
            // Texture is managed by Dalamud's texture provider, no need to dispose
        }
    }
}
