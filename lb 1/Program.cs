
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;


// 1. МОДЕЛІ ДАНИХ


// Декартові координати 2D
public readonly struct CartesianPoint2D
{
    public double X { get; }
    public double Y { get; }

    public CartesianPoint2D(double x, double y)
    {
        X = x;
        Y = y;
    }

    public static CartesianPoint2D FromPolar(PolarPoint p)
    {
        return new CartesianPoint2D(
            p.Radius * Math.Cos(p.Angle),
            p.Radius * Math.Sin(p.Angle)
        );
    }
}

// Полярні координати
public readonly struct PolarPoint
{
    public double Radius { get; }
    public double Angle { get; }

    public PolarPoint(double radius, double angle)
    {
        Radius = radius;
        Angle = angle;
    }

    public static PolarPoint FromCartesian(CartesianPoint2D p)
    {
        return new PolarPoint(
            Math.Sqrt(p.X * p.X + p.Y * p.Y),
            Math.Atan2(p.Y, p.X)
        );
    }
}

// Декартові координати 3D
public readonly struct CartesianPoint3D
{
    public double X { get; }
    public double Y { get; }
    public double Z { get; }

    public CartesianPoint3D(double x, double y, double z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    public static CartesianPoint3D FromSpherical(SphericalPoint p)
    {
        double sinPolar = Math.Sin(p.PolarAngle);

        return new CartesianPoint3D(
            p.Radius * sinPolar * Math.Cos(p.Azimuth),
            p.Radius * sinPolar * Math.Sin(p.Azimuth),
            p.Radius * Math.Cos(p.PolarAngle)
        );
    }
}

// Сферичні координати
public readonly struct SphericalPoint
{
    public double Radius { get; }
    public double Azimuth { get; }
    public double PolarAngle { get; }

    public SphericalPoint(double radius, double azimuth, double polarAngle)
    {
        Radius = radius;
        Azimuth = azimuth;
        PolarAngle = polarAngle;
    }

    public static SphericalPoint FromCartesian(CartesianPoint3D p)
    {
        double radius = Math.Sqrt(
            p.X * p.X + p.Y * p.Y + p.Z * p.Z
        );

        double azimuth = Math.Atan2(p.Y, p.X);

        double polarAngle = radius == 0
            ? 0
      : Math.Acos(Math.Max(-1.0,Math.Min(1.0, p.Z / radius)));

        return new SphericalPoint(radius, azimuth, polarAngle);
    }
}


// 2. ОБЧИСЛЕННЯ ВІДСТАНЕЙ


public static class DistanceCalculator
{
    // Евклідова відстань 2D
    public static double Cartesian2D(
        CartesianPoint2D p1,
        CartesianPoint2D p2)
    {
        double dx = p2.X - p1.X;
        double dy = p2.Y - p1.Y;

        return Math.Sqrt(dx * dx + dy * dy);
    }

    // Відстань у полярних координатах
    public static double Polar2D(
        PolarPoint p1,
        PolarPoint p2)
    {
        double delta = p1.Angle - p2.Angle;

        double d2 =
            p1.Radius * p1.Radius +
            p2.Radius * p2.Radius -
            2 * p1.Radius * p2.Radius * Math.Cos(delta);

        return Math.Sqrt(Math.Max(0, d2));
    }

    // Евклідова відстань 3D
    public static double Cartesian3D(
        CartesianPoint3D p1,
        CartesianPoint3D p2)
    {
        double dx = p2.X - p1.X;
        double dy = p2.Y - p1.Y;
        double dz = p2.Z - p1.Z;

        return Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    // Пряма відстань (хорда) у сферичних координатах
    public static double SphericalChord(
        SphericalPoint p1,
        SphericalPoint p2)
    {
        double cosAngle =
            Math.Sin(p1.PolarAngle) *
            Math.Sin(p2.PolarAngle) *
            Math.Cos(p1.Azimuth - p2.Azimuth)
            +
            Math.Cos(p1.PolarAngle) *
            Math.Cos(p2.PolarAngle);

        double d2 =
            p1.Radius * p1.Radius +
            p2.Radius * p2.Radius -
            2 * p1.Radius * p2.Radius * cosAngle;

        return Math.Sqrt(Math.Max(0, d2));
    }

    // Дугова відстань по поверхні сфери
    public static double SphericalArc(
        SphericalPoint p1,
        SphericalPoint p2)
    {
        double cosAngle =
            Math.Sin(p1.PolarAngle) *
            Math.Sin(p2.PolarAngle) *
            Math.Cos(p1.Azimuth - p2.Azimuth)
            +
            Math.Cos(p1.PolarAngle) *
            Math.Cos(p2.PolarAngle);

        cosAngle = Math.Max(-1.0,Math.Min(1.0, cosAngle));

        return p1.Radius * Math.Acos(cosAngle);
    }
}


// 3. БЕНЧМАРКІНГ


public static class Benchmark
{
    private const int Repetitions = 5;

    // Вимірювання часу виконання
    public static double Measure(Action action)
    {
        double[] times = new double[Repetitions];

        for (int i = 0; i < Repetitions; i++)
        {
            GC.KeepAlive(0);

            Stopwatch stopwatch = Stopwatch.StartNew();

            action();

            stopwatch.Stop();

            times[i] = stopwatch.Elapsed.TotalMilliseconds;
        }

        Array.Sort(times);

        // Медіана п'яти вимірювань
        return times[Repetitions / 2];
    }
}


// 4. ТЕСТУВАННЯ ПЕРЕТВОРЕНЬ


public static class Tests
{
    private const double Epsilon = 1e-9;

    public static void Run()
    {
        Console.WriteLine("=== ПЕРЕВІРКА ПЕРЕТВОРЕНЬ ===");

        // 2D
        CartesianPoint2D original2D =
            new CartesianPoint2D(3, 4);

        PolarPoint polar =
            PolarPoint.FromCartesian(original2D);

        CartesianPoint2D restored2D =
            CartesianPoint2D.FromPolar(polar);

        bool test2D =
            Math.Abs(original2D.X - restored2D.X) < Epsilon &&
            Math.Abs(original2D.Y - restored2D.Y) < Epsilon;

        Console.WriteLine(
            $"2D: {(test2D ? "УСПІШНО" : "ПОМИЛКА")}"
        );

        // 3D
        CartesianPoint3D original3D =
            new CartesianPoint3D(3, 4, 5);

        SphericalPoint spherical =
            SphericalPoint.FromCartesian(original3D);

        CartesianPoint3D restored3D =
            CartesianPoint3D.FromSpherical(spherical);

        bool test3D =
            Math.Abs(original3D.X - restored3D.X) < Epsilon &&
            Math.Abs(original3D.Y - restored3D.Y) < Epsilon &&
            Math.Abs(original3D.Z - restored3D.Z) < Epsilon;

        Console.WriteLine(
            $"3D: {(test3D ? "УСПІШНО" : "ПОМИЛКА")}"
        );

        Console.WriteLine();
    }
}

// 5. ГОЛОВНА ПРОГРАМА

class Program
{
    private const int N = 100_000;

    static void Main()
    {
        Tests.Run();

        Random random = new Random(42);

        // 5.1. ПІДГОТОВКА ДАНИХ 2D

        var polarPairs = new (PolarPoint, PolarPoint)[N];

        var cartesianPairs = new
            (CartesianPoint2D, CartesianPoint2D)[N];

        for (int i = 0; i < N; i++)
        {
            PolarPoint p1 = new PolarPoint(
                random.NextDouble() * 100,
                random.NextDouble() * 2 * Math.PI
            );

            PolarPoint p2 = new PolarPoint(
                random.NextDouble() * 100,
                random.NextDouble() * 2 * Math.PI
            );

            polarPairs[i] = (p1, p2);

            cartesianPairs[i] = (
                CartesianPoint2D.FromPolar(p1),
                CartesianPoint2D.FromPolar(p2)
            );
        }

        // ======================================
        // 5.2. БЕНЧМАРК 2D
        // ======================================

        Console.WriteLine("=== БЕНЧМАРК 2D ===");

        double result = 0;

        double polar2DTime = Benchmark.Measure(() =>
        {
            double sum = 0;

            foreach (var pair in polarPairs)
                sum += DistanceCalculator.Polar2D(
                    pair.Item1, pair.Item2);

            result = sum;
        });

        double cartesian2DTime = Benchmark.Measure(() =>
        {
            double sum = 0;

            foreach (var pair in cartesianPairs)
                sum += DistanceCalculator.Cartesian2D(
                    pair.Item1, pair.Item2);

            result = sum;
        });

        Console.WriteLine(
            $"А. Полярні координати: {polar2DTime:F4} мс"
        );

        Console.WriteLine(
            $"Б. Декартові координати: {cartesian2DTime:F4} мс"
        );

        Console.WriteLine();

        // ======================================
        // 5.3. ПІДГОТОВКА ДАНИХ 3D
        // ======================================

        var sphericalPairs =
            new (SphericalPoint, SphericalPoint)[N];

        var cartesian3DPairs =
            new (CartesianPoint3D, CartesianPoint3D)[N];

        for (int i = 0; i < N; i++)
        {
            // Однаковий радіус для обох точок
            double radius = 1 + random.NextDouble() * 100;

            SphericalPoint p1 = new SphericalPoint(
                radius,
                random.NextDouble() * 2 * Math.PI,
                random.NextDouble() * Math.PI
            );

            SphericalPoint p2 = new SphericalPoint(
                radius,
                random.NextDouble() * 2 * Math.PI,
                random.NextDouble() * Math.PI
            );

            sphericalPairs[i] = (p1, p2);

            cartesian3DPairs[i] = (
                CartesianPoint3D.FromSpherical(p1),
                CartesianPoint3D.FromSpherical(p2)
            );
        }

        // ======================================
        // 5.4. БЕНЧМАРК 3D
        // ======================================

        Console.WriteLine("=== БЕНЧМАРК 3D ===");

        double chordTime = Benchmark.Measure(() =>
        {
            double sum = 0;

            foreach (var pair in sphericalPairs)
                sum += DistanceCalculator.SphericalChord(
                    pair.Item1, pair.Item2);

            result = sum;
        });

        double arcTime = Benchmark.Measure(() =>
        {
            double sum = 0;

            foreach (var pair in sphericalPairs)
                sum += DistanceCalculator.SphericalArc(
                    pair.Item1, pair.Item2);

            result = sum;
        });

        double cartesian3DTime = Benchmark.Measure(() =>
        {
            double sum = 0;

            foreach (var pair in cartesian3DPairs)
                sum += DistanceCalculator.Cartesian3D(
                    pair.Item1, pair.Item2);

            result = sum;
        });

        Console.WriteLine(
            $"А. Сферична (хорда): {chordTime:F4} мс"
        );

        Console.WriteLine(
            $"Б. Сферична (дуга): {arcTime:F4} мс"
        );

        Console.WriteLine(
            $"В. Декартова: {cartesian3DTime:F4} мс"
        );

        GC.KeepAlive(result);

        Console.WriteLine();
        Console.WriteLine("Бенчмаркінг завершено.");
    }
}
