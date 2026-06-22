using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace MauiFreezeRepro
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
        }

        private async void OnTriggerBugClicked(object sender, EventArgs e)
        {
            TriggerBtn.IsEnabled = false;
            try
            {
                StatusLabel.Text = "Simulating: Fading to black...";
                
                // Mimic GnollHack's GUI_CMD_FADE_TO_BLACK
                MainGrid.IsEnabled = false;
                MainCanvasView.Opacity = 1.0;
                
                // Fade out to black (set opacity to 0.0)
                await MainCanvasView.FadeTo(0.0, 500);

                StatusLabel.Text = "Simulating: Generating dungeon level...";
                // Mimic the C-engine synchronous work blocking between requests
                await Task.Delay(1000);

                StatusLabel.Text = "Simulating: Fading from black...";

                // Mimic GnollHack's DoPolling / PollRequestQueue behavior.
                // Under .NET MAUI 10.0.60 on iOS, this blocks/hangs forever at the Task.WhenAll.
                //
                // Why?
                // 1. PR #31340 (introduced in 10.0.60) aggressively sets the native iOS UIView's 
                //    BackgroundColor to null when no background color or brush is defined on the MAUI ContentView.
                // 2. When combined with Opacity = 0.0, CoreAnimation optimizes or drops the layer entirely 
                //    from rendering.
                // 3. Since the view's layer/window is not active/visible, MAUI's AnimationManager does not 
                //    receive animation frame ticks or CADisplayLink callbacks for this view.
                // 4. As a result, the TaskCompletionSource returned by FadeTo() never completes, and the 
                //    resulting Task remains in a running/waiting state.
                // 5. This causes Task.WhenAll(tasks) to block forever, freezing the UI/game pipeline.
                await MainThread.InvokeOnMainThreadAsync(async () => 
                {
                    var tasks = new List<Task>();
                    tasks.Add(FadeFromBlack(500));
                    
                    // CRITICAL HANG POINT on MAUI 10.0.60 (works in 10.0.50):
                    await Task.WhenAll(tasks);
                });

                StatusLabel.Text = "Success! (If you see this, the freeze did not occur)";
            }
            catch (Exception ex)
            {
                StatusLabel.Text = $"Error: {ex.Message}";
            }
            finally
            {
                TriggerBtn.IsEnabled = true;
            }
        }

        private async Task FadeFromBlack(uint milliseconds)
        {
            MainGrid.IsEnabled = true;
            MainCanvasView.Opacity = 0.0;
            // Animate canvas back to fully opaque (fade from black)
            await MainCanvasView.FadeTo(1.0, milliseconds);
        }
    }
}
