using Microsoft.Maui.Controls;

namespace MauiFreezeRepro
{
    /// <summary>
    /// Custom ContentView mimicking GnollHack's SwitchableCanvasView.
    /// This view has no explicit BackgroundColor or Background set.
    /// Leaving the background unset causes .NET MAUI 10.0.60 (via iOS PR #31340) to assign null
    /// to the native iOS UIView's BackgroundColor.
    /// 
    /// When Opacity is animated or set to 0.0, the combination of a null background color
    /// and 0.0 opacity causes the native iOS CALayer/UIView to be discarded or optimized out by CoreAnimation.
    /// Subsequently, Microsoft.Maui.Controls' AnimationManager fails to receive animation ticks/callbacks
    /// for the detached view, causing FadeToAsync to hang indefinitely (its TaskCompletionSource never completes).
    /// </summary>
    public class MyCustomContentView : ContentView
    {
        public MyCustomContentView()
        {
            // Intentionally empty. Do not set BackgroundColor or Background.
        }
    }
}
