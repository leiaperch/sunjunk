using System;

namespace Coop.Tests
{
    public static class Check
    {
        private const int Shown = 25;
        public static int Passed, Failed;

        public static void That(bool ok, string what)
        {
            if (ok) Passed++;
            else if (++Failed <= Shown) Console.WriteLine("ÉCHEC : " + what);
        }

        public static void Near(double a, double b, double tolerance, string what) =>
            That(Math.Abs(a - b) <= tolerance, $"{what} : {a} au lieu de {b}");
    }
}
