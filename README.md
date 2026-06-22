# .NET MAUI iOS FadeTo Freeze/Hang Reproduction

This repository contains a minimal, self-contained reproduction of a regression in **.NET MAUI 10.0.60** where calling `FadeTo(...)` (or other animations) on a `ContentView` (or custom subclass of it) that does not have an explicit `BackgroundColor` or `Background` set, and whose `Opacity` is set to `0.0`, hangs indefinitely on iOS.

---

## The Issue

When running on iOS, calling `await VisualElement.FadeTo(1.0, ...)` on a `ContentView` (or a subclass) starting from `Opacity = 0.0` with no explicit background set will block forever. The task returned by `FadeTo(...)` never completes. If this task is awaited on the main UI/game thread (for example, with `Task.WhenAll`), it freezes the entire application interface.

This bug is particularly disruptive for apps and games that perform screen transitions (like fading in/out a main view) by hiding a container view (`Opacity = 0.0`) and then fading it back in.

### Root Cause

This regression was introduced in .NET MAUI **10.0.60** by [PR #31340](https://github.com/dotnet/maui/pull/31340).
Specifically:
1. **Background Reset**: When a view has no explicit background color or brush set, the platform extension explicitly assigns `null` to the native iOS `UIView.BackgroundColor`.
2. **CoreAnimation Optimization**: On iOS, if a `UIView` has a `null` (fully transparent) background color and its `Opacity` is set to `0.0`, iOS CoreAnimation optimizes or completely drops the view's `CALayer` from the active rendering tree.
3. **No Animation Ticks**: The .NET MAUI `AnimationManager` relies on `CADisplayLink` (via the native rendering loop) to drive ticks and update animation values. Since the view's layer is optimized out, the native tick updates for this specific view are never dispatched.
4. **Indefinite Hang**: The internal `TaskCompletionSource` for the animation is never resolved, resulting in an unresolved `Task`.

---

## Project Structure

- **[MauiFreezeRepro.slnx](file:///c:/repos/reproduction/MauiFreezeRepro/MauiFreezeRepro.slnx)**: Solution configuration.
- **[IssueTemplate.md](file:///c:/repos/reproduction/MauiFreezeRepro/IssueTemplate.md)**: Original markdown bug report template detailing version info, regression details, and environment info.
- **[MauiFreezeRepro/](file:///c:/repos/reproduction/MauiFreezeRepro/MauiFreezeRepro)**: Main MAUI application project containing:
  - **[MyCustomContentView.cs](file:///c:/repos/reproduction/MauiFreezeRepro/MauiFreezeRepro/MyCustomContentView.cs)**: Custom `ContentView` representing the reproduction component (lacking a background).
  - **[MainPage.xaml](file:///c:/repos/reproduction/MauiFreezeRepro/MauiFreezeRepro/MainPage.xaml)** & **[MainPage.xaml.cs](file:///c:/repos/reproduction/MauiFreezeRepro/MauiFreezeRepro/MainPage.xaml.cs)**: Main interface and simulation logic.

---

## Steps to Reproduce

1. **Setup**:
   Ensure you have the .NET 10 SDK installed with the MAUI workload.
2. **Build and Run**:
   Run the application on an **iOS Simulator** or **iOS Device** targeting **.NET MAUI 10.0.60**.
3. **Simulate**:
   - Tap the **"Trigger Dungeon Level Change"** button.
   - Observe the UI state transitions:
     - *"Simulating: Fading to black..."* (Completes because it starts from `Opacity = 1.0`).
     - *"Simulating: Generating dungeon level..."* (Completes).
     - *"Simulating: Fading from black..."*
   - **Bug**: The status remains stuck at *"Simulating: Fading from black..."* indefinitely. The button is disabled and the UI execution pipeline is hung.

---

## Verifying the Regression

You can easily verify that this is a regression by downgrading the MAUI workload version in the project:

1. Open **[MauiFreezeRepro.csproj](file:///c:/repos/reproduction/MauiFreezeRepro/MauiFreezeRepro/MauiFreezeRepro.csproj)**.
2. Locate the `<MauiVersion>` property:
   ```xml
   <!-- Explicitly force 10.0.60 to reproduce the bug -->
   <MauiVersion>10.0.60</MauiVersion>
   ```
3. Change it to `10.0.50` (or toggle the commented version in the project file):
   ```xml
   <MauiVersion>10.0.50</MauiVersion>
   ```
4. Rebuild and run the application.
5. Tap **"Trigger Dungeon Level Change"** and observe that the transition succeeds, updating to:
   *"Success! (If you see this, the freeze did not occur)"*.

---

## Workarounds

### 1. Define an Explicit Background Color (Recommended)
Defining even a transparent background color prevents the native `UIView.BackgroundColor` from being set to `null`, ensuring the layer remains in the rendering tree:

**In XAML**:
```xml
<local:MyCustomContentView x:Name="MainCanvasView" BackgroundColor="Transparent" ... />
```

**In C# Code**:
```csharp
public MyCustomContentView()
{
    // Workaround: Prevent native UIView.BackgroundColor from being assigned null
    BackgroundColor = Colors.Transparent;
}
```

### 2. Avoid Awaiting or Blocking
If an explicit background color cannot be defined, avoid awaiting the `FadeTo` task directly on the main thread via blocking constructs like `Task.WhenAll(tasks)` when starting animations with `Opacity = 0.0`.

---

## License

This project is licensed under the MIT License - see the [LICENSE](file:///c:/repos/reproduction/MauiFreezeRepro/LICENSE) file for details.
