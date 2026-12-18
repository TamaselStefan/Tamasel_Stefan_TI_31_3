// Distanta Manhattan intre 2 vectori.
// Vectorii sunt rari: un cuvant care lipseste are valoarea 0.
// Este o distanta: mai mic = mai asemanator (0 = vectori identici).
static class Similaritate
{
    // d(x, x') = suma |x_i - x'_i|
    public static double Manhattan(Dictionary<string, double> x, Dictionary<string, double> y)
    {
        double suma = 0;
        foreach (string cuvant in x.Keys.Union(y.Keys))
            suma += Math.Abs(Valoare(x, cuvant) - Valoare(y, cuvant));
        return suma;
    }

    static double Valoare(Dictionary<string, double> vector, string cuvant)
    {
        return vector.TryGetValue(cuvant, out double valoare) ? valoare : 0;
    }
}
