using System.Drawing;
using OpenQA.Selenium;
using OpenQA.Selenium.Interactions;

namespace TestAutomation.Core.Mobile;

/// <summary>One-finger gestures in screen coordinates.</summary>
public static class TouchGestures
{
    public static void Tap(WebDriver driver, Point point, int holdMs = 100) => Swipe(driver, point, point, holdMs);

    public static void Swipe(WebDriver driver, Point start, Point end, int durationMs = 500)
    {
        var finger = new PointerInputDevice(PointerKind.Touch, "finger");
        var gesture = new ActionSequence(finger);
        gesture.AddAction(finger.CreatePointerMove(CoordinateOrigin.Viewport, start.X, start.Y, TimeSpan.Zero));
        gesture.AddAction(finger.CreatePointerDown(MouseButton.Left));
        gesture.AddAction(finger.CreatePointerMove(
            CoordinateOrigin.Viewport, end.X, end.Y, TimeSpan.FromMilliseconds(durationMs)));
        gesture.AddAction(finger.CreatePointerUp(MouseButton.Left));
        driver.PerformActions([gesture]);
    }

    public static Point CenterOf(IWebElement element)
    {
        Point location = element.Location;
        Size size = element.Size;
        return new Point(location.X + size.Width / 2, location.Y + size.Height / 2);
    }
}
