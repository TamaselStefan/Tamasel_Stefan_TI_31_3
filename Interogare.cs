// Etapa 2: interogarea setului de date (pasii din sectiunea 4 a indrumarului).
static class Interogare
{
    const int NumarRezultate = 10;

    // Normalizare "Suma 1" (TF * IDF, IDF cu log in baza 10) si distanta Manhattan.

    // fisierInterogari = null -> interogarile se citesc de la tastatura.
    // Altfel se citesc din fisier (o interogare pe linie), iar rezultatele
    // se salveaza si in fisierRezultate.
    public static void Porneste(List<Articol> articole, string fisierInterogari, string fisierRezultate)
    {
        // Pasul 2: normalizam fiecare vector de document separat.
        Dictionary<string, double> idf = Normalizare.CalculeazaIdf(articole);
        var vectori = new List<Dictionary<string, double>>();
        foreach (Articol articol in articole)
            vectori.Add(Normalizare.SumaUnu(articol.Frecvente, idf));

        if (fisierInterogari == null)
        {
            while (true)
            {
                // Pasul 3: citim interogarea de la tastatura.
                Console.Write("\nInterogare (Enter fara text pentru iesire): ");
                string interogare = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(interogare))
                    break;

                foreach (string linie in Cauta(interogare, articole, vectori, idf))
                    Console.WriteLine(linie);
            }
            return;
        }

        // Pasul 3: citim interogarile din fisier, cate una pe linie (liniile goale se sar).
        using var scriitor = new StreamWriter(fisierRezultate);
        int numar = 0;
        foreach (string interogare in File.ReadLines(fisierInterogari))
        {
            if (string.IsNullOrWhiteSpace(interogare))
                continue;

            numar++;
            var linii = new List<string> { "", $"Interogarea {numar}: {interogare.Trim()}" };
            linii.AddRange(Cauta(interogare, articole, vectori, idf));

            foreach (string linie in linii)
            {
                Console.WriteLine(linie);
                scriitor.WriteLine(linie);
            }
        }

        Console.WriteLine($"\n{numar} interogari. Rezultatele au fost salvate in {fisierRezultate}");
    }

    // Pasii 4-8 pentru o singura interogare. Intoarce liniile de afisat.
    static List<string> Cauta(string interogare, List<Articol> articole,
                              List<Dictionary<string, double>> vectori, Dictionary<string, double> idf)
    {
        var rezultat = new List<string>();

        // Pasii 4-5: aceeasi prelucrare ca la articole, apoi vector in dictionarul global.
        var frecvente = PrelucrareText.NumaraCuvinte(PrelucrareText.ExtrageCuvinte(interogare));
        var vectorInterogare = Normalizare.SumaUnu(frecvente, idf);

        var ignorate = frecvente.Keys.Where(c => !idf.ContainsKey(c)).ToList();
        rezultat.Add("Cuvinte folosite: " + string.Join(" ", vectorInterogare.Keys));
        if (ignorate.Count > 0)
            rezultat.Add("Cuvinte care nu sunt in dictionar (ignorate): " + string.Join(" ", ignorate));
        if (vectorInterogare.Count == 0)
        {
            rezultat.Add("Niciun cuvant din interogare nu este in dictionar.");
            return rezultat;
        }

        // Pasul 6: distanta Manhattan dintre interogare si fiecare document.
        var rezultate = new List<(Articol Articol, double Valoare)>();
        for (int i = 0; i < articole.Count; i++)
            rezultate.Add((articole[i], Similaritate.Manhattan(vectorInterogare, vectori[i])));

        // Pasul 7: cele mai asemanatoare documente primele (distanta cea mai mica).
        var ordonate = rezultate.OrderBy(r => r.Valoare);

        // Pasul 8: numele documentelor si distanta Manhattan.
        rezultat.Add($"Cele mai asemanatoare {NumarRezultate} documente (Suma 1, Manhattan):");
        int loc = 1;
        foreach (var (articol, valoare) in ordonate.Take(NumarRezultate))
        {
            rezultat.Add($"{loc,3}. {articol.Nume,-10} {valoare,10:F4}   {articol.Eticheta}  {string.Join(" ", articol.Topicuri)}");
            loc++;
        }

        return rezultat;
    }
}
