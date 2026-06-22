# Bug Report: iOS FadeTo Hangs Indefinitely on Background-less ContentView (Regression in 10.0.60)

## Description
When running on iOS, calling `await VisualElement.FadeTo(1.0, ...)` (or any other animation) on a `ContentView` (or custom subclass of it) that does not have an explicit `BackgroundColor` or `Background` set, and whose `Opacity` is set to `0.0`, hangs indefinitely. The task returned by `FadeTo(...)` never completes, which can freeze the entire UI/game thread pipeline if awaited or monitored with `Task.WhenAll`.

### Root Cause Analysis
This is a regression introduced in .NET MAUI **10.0.60** by [PR #31340](https://github.com/dotnet/maui/pull/31340) (commit `f34ed80e87515f4cb3df02188ab6fa7b12275466`), which was intended to reset background colors correctly.
Specifically, in `Microsoft.Maui.Platform.ViewExtensions.UpdateBackground` (or iOS-specific handlers), when a view has no explicit background set, the native `UIView.BackgroundColor` is explicitly assigned `null`.

On iOS:
1. When a `UIView` (like the underlying platform view for `ContentView`) has its native background color set to `null` (making it fully transparent) AND its `Opacity` is set to `0.0`, iOS CoreAnimation optimizes/drops the view's CALayer from the active rendering tree because it is completely invisible.
2. In .NET MAUI, animations are driven by the `AnimationManager` which relies on `CADisplayLink` (via the native rendering loop) to tick and update values.
3. Because the view/layer is optimized/dropped by CoreAnimation due to having a `null` background and `0.0` opacity, the native tick updates for this specific view's animation are never dispatched or processed.
4. As a result, the `TaskCompletionSource` inside MAUI's animation extensions never finishes, leaving the `FadeTo` task running/waiting forever.

This bug heavily impacts apps and games (such as GnollHack) that perform screen transitions (like fading in/out a main view) by hiding a container view (`Opacity = 0.0`) and then fading it back in.

---

## Steps to Reproduce
1. Clone the reproduction repository (or build the attached project).
2. Run the application on an **iOS Simulator** or **iOS Device** targeting **.NET MAUI 10.0.60**.
3. Tap the **"Trigger Dungeon Level Change"** button.
4. Observe the status updates:
   - It transitions: *"Simulating: Fading to black..."* (completes correctly because the view starts with `Opacity = 1.0`).
   - It updates: *"Simulating: Generating dungeon level..."* (completes correctly).
   - It starts: *"Simulating: Fading from black..."*.
   - **Bug:** The status remains stuck at *"Simulating: Fading from black..."* forever. The UI freezes because the animation `FadeTo` task never completes.

### Verification of Regression (Downgrade to 10.0.50)
1. Open the project file `MauiFreezeRepro.csproj`.
2. Locate the `<MauiVersion>` tag:
   ```xml
   <!-- Explicitly force 10.0.60 to reproduce the bug -->
   <MauiVersion>10.0.60</MauiVersion>
   ```
3. Change it to `10.0.50` (or comment out `10.0.60` and uncomment `10.0.50`).
4. Rebuild and run the application on the same iOS device/simulator.
5. Tap the **"Trigger Dungeon Level Change"** button.
6. Observe that it successfully completes the entire cycle and shows: *"Success! (If you see this, the freeze did not occur)"*.

---

## Link to public reproduction project repository
[Link to public reproduction repository once uploaded]

---

## Version with bug
10.0.60

---

## Is this a regression from previous behavior?
Yes, this used to work in .NET MAUI.

---

## Last version that worked well
10.0.50

---

## Affected platforms
- iOS

---

## Affected platform versions
iOS 15.0 and up

---

## Did you find any workaround?
### Workaround 1: Define an explicit background color
Setting an explicit (even transparent) background color on the custom view prevents the native `UIView.BackgroundColor` from being set to `null`, ensuring CoreAnimation does not discard the layer and that animations continue to tick.
In C# code:
```csharp
public MyCustomContentView()
{
    // Workaround: Prevent native UIView.BackgroundColor from being assigned null
    BackgroundColor = Colors.Transparent;
}
```
Or in XAML:
```xml
<local:MyCustomContentView x:Name="MainCanvasView" BackgroundColor="Transparent" ... />
```

### Workaround 2: Explicitly toggle visibility or avoid Task.WhenAll blocking
Ensure the view's opacity/rendering state is not completely collapsed during animation starts, or do not await the completion of the `FadeTo` task when beginning from `Opacity = 0.0` unless a background is guaranteed.
