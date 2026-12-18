// 2. Normalizarea vectorilor: pondere(d, a) = TF(d, a) * IDF(a).
// n(d, a) = de cate ori apare cuvantul "a" in documentul "d".
static class Normalizare
{
    // IDF(a) = log10(|D| / |D_a|)   (logaritm in baza 10)
    // |D| = numarul de documente, |D_a| = numarul de documente care contin cuvantul "a".
    public static Dictionary<string, double> CalculeazaIdf(List<Articol> articole)
    {
        var documenteCuCuvant = new Dictionary<string, int>();
        foreach (Articol articol in articole)
        {
            foreach (string cuvant in articol.Frecvente.Keys)
            {
                if (documenteCuCuvant.ContainsKey(cuvant))
                    documenteCuCuvant[cuvant]++;
                else
                    documenteCuCuvant[cuvant] = 1;
            }
        }

        var idf = new Dictionary<string, double>();
        foreach (var (cuvant, numar) in documenteCuCuvant)
            idf[cuvant] = Math.Log10((double)articole.Count / numar);
        return idf;
    }

    // Normalizarea "Suma 1": transforma frecventele unui document (sau ale interogarii)
    // in ponderi TF * IDF, cu TF(d, a) = n(d, a) / suma tuturor n din document.
    // Cuvintele care nu sunt in dictionarul global (nu au IDF) sunt ignorate
    // (nici nu intra in suma). Cuvintele care lipsesc din rezultat au valoarea 0.
    public static Dictionary<string, double> SumaUnu(Dictionary<string, int> frecvente,
                                                     Dictionary<string, double> idf)
    {
        var ponderi = new Dictionary<string, double>();

        // Suma aparitiilor, doar pentru cuvintele care sunt in dictionar.
        int suma = frecvente.Where(f => idf.ContainsKey(f.Key)).Sum(f => f.Value);
        if (suma == 0)
            return ponderi;

        foreach (var (cuvant, n) in frecvente)
        {
            if (!idf.ContainsKey(cuvant))
                continue;

            double tf = (double)n / suma;
            ponderi[cuvant] = tf * idf[cuvant];
        }

        return ponderi;
    }
}
