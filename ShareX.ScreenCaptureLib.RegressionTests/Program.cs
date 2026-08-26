using ShareX.ScreenCaptureLib;
using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();

        int failures = 0;
        failures += TestRegionCaptureUsesFormCoordinates();

        return failures == 0 ? 0 : 1;
    }

    private static int TestRegionCaptureUsesFormCoordinates()
    {
        using Bitmap canvas = new Bitmap(800, 600);
        using RegionCaptureForm form = new RegionCaptureForm(
            RegionCaptureMode.Default,
            new RegionCaptureOptions
            {
                DetectWindows = false,
                EnableAnimations = false
            },
            canvas)
        {
            Bounds = new Rectangle(100, 100, 800, 600)
        };

        _ = form.Handle;

        Rectangle localSelection = new Rectangle(20, 30, 200, 100);
        SetSelectedRegion(form, localSelection);

        Rectangle expected = new Rectangle(120, 130, 200, 100);
        Rectangle actual = form.GetSelectedRectangle();

        if (actual != expected)
        {
            Console.Error.WriteLine($"FAIL: Expected selected screen region {expected}, but region capture reported {actual}.");
            return 1;
        }

        Console.WriteLine($"PASS: Region capture translated the client selection to {actual}.");
        return 0;
    }

    private static void SetSelectedRegion(RegionCaptureForm form, Rectangle selection)
    {
        PropertyInfo shapeManagerProperty = typeof(RegionCaptureForm).GetProperty(
            "ShapeManager",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        object shapeManager = shapeManagerProperty.GetValue(form)!;

        MethodInfo createShapeMethod = shapeManager.GetType().GetMethod(
            "CreateShape",
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            new[] { typeof(ShapeType) },
            null)!;
        BaseShape shape = (BaseShape)createShapeMethod.Invoke(shapeManager, new object[] { ShapeType.RegionRectangle })!;
        shape.Rectangle = selection;

        PropertyInfo currentShapeProperty = shapeManager.GetType().GetProperty(
            "CurrentShape",
            BindingFlags.Instance | BindingFlags.Public)!;
        currentShapeProperty.SetValue(shapeManager, shape);

        PropertyInfo resultProperty = typeof(RegionCaptureForm).GetProperty(nameof(RegionCaptureForm.Result))!;
        resultProperty.SetValue(form, RegionResult.Region);
    }
}
