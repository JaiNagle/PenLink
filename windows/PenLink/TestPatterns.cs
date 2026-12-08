namespace PenLink;

public static class TestPatterns
{
    /// <summary>
    /// Moves the pen in a circle around the middle of the mapped monitor. With
    /// <paramref name="contact"/> it draws, with pressure rising and falling, so a
    /// pressure-sensitive brush shows a stroke that swells and thins.
    /// </summary>
    public static void Circle(PenInjector injector, bool contact, int delayMs)
    {
        if (delayMs > 0) Thread.Sleep(delayMs);
        const int steps = 240;
        ushort seq = 0;
        for (int i = 0; i <= steps; i++)
        {
            double t = (double)i / steps;
            double a = t * Math.PI * 2;
            float pressure = (float)(0.15 + 0.85 * Math.Sin(t * Math.PI));
            injector.Inject(new PenSample(
                InContact: contact && i > 0 && i < steps,
                InRange: true, Barrel: false, Eraser: false,
                Seq: seq++, TimestampUs: 0,
                X: (float)(0.5 + 0.15 * Math.Cos(a)),
                Y: (float)(0.5 + 0.15 * Math.Sin(a)),
                Pressure: pressure, TiltX: 0, TiltY: 0, Rotation: 0));
            Thread.Sleep(4);
        }
        injector.Lift();
    }
}
