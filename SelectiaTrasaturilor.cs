using System.Globalization;

// Laboratorul 3: selectia trasaturilor cu castigul informational (IG).
// Porneste de la fisierul rezultat la Extragerea trasaturilor (@attribute / @data).
static class SelectiaTrasaturilor
{
    // Pragul: cate atribute pastram (cele cu cel mai mare castig informational).
    const int NumarAtribute = 100;

    // Un document din sectiunea @data: nume # pozitie:frecventa ... # topicuri # Training/Testing
    record Document(string Nume, Dictionary<int, int> Vector, string Topicuri, string Set, string Linie)
    {
        // Clasa documentului = primul lui topic (un articol poate avea mai multe topicuri).
        public string Clasa => Topicuri.Split(' ')[0];
    }

    public static void Ruleaza(string fisierVectori)
    {
        CitesteFisier(fisierVectori, out List<string> atribute, out List<Document> documente);
        string inceputNume = Path.ChangeExtension(fisierVectori, null);

        // Etapa 1: relevanta fiecarui atribut. @data se copiaza neschimbat.
        double[] castig = CalculeazaCastig(atribute.Count, documente);
        string fisierCastig = inceputNume + "_IG.txt";
        ScrieFisierCuCastig(fisierCastig, atribute, castig, documente);

        // Etapa 2: selectia propriu-zisa. Pastram pozitiile (vechi) ale celor mai bune atribute,
        // apoi le punem inapoi in ordinea din dictionar.
        List<int> pastrate = Enumerable.Range(0, atribute.Count)
            .OrderByDescending(i => castig[i])
            .Take(NumarAtribute)
            .OrderBy(i => i)
            .ToList();

        // Cate un fisier pentru fiecare set: Training si Testing (sau All la Reuters_7083).
        foreach (string set in documente.Select(d => d.Set).Distinct())
        {
            string fisierSet = inceputNume + "_" + set + "_selectat.txt";
            ScrieFisierSelectat(fisierSet, atribute, castig, pastrate, documente.Where(d => d.Set == set));
        }
    }

    // Citeste dictionarul (@attribute) si documentele (@data) din fisierul de la Laboratorul 1.
    static void CitesteFisier(string fisier, out List<string> atribute, out List<Document> documente)
    {
        atribute = new List<string>();
        documente = new List<Document>();
        bool suntemInData = false;

        foreach (string linie in File.ReadLines(fisier))
        {
            if (linie == "@data")
            {
                suntemInData = true;
                continue;
            }

            if (!suntemInData)
            {
                atribute.Add(linie.Split(' ')[1]);   // "@attribute cuvant"
                continue;
            }

            string[] parti = linie.Split(" # ");
            var vector = new Dictionary<int, int>();
            foreach (string pereche in parti[1].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] pozitieFrecventa = pereche.Split(':');
                vector[int.Parse(pozitieFrecventa[0])] = int.Parse(pozitieFrecventa[1]);
            }

            documente.Add(new Document(parti[0], vector, parti[2], parti[3], linie));
        }
    }

    // Gain(S, A) = Entropy(S) - |S_A>0| / |S| * Entropy(S_A>0) - |S_A=0| / |S| * Entropy(S_A=0)
    // Reprezentare binara: conteaza doar daca atributul apare (>0) sau nu (=0) in document.
    static double[] CalculeazaCastig(int numarAtribute, List<Document> documente)
    {
        // Cate documente din fiecare clasa are tot setul S.
        var claseS = new Dictionary<string, int>();
        foreach (Document document in documente)
            Adauga(claseS, document.Clasa);
        double entropieS = Entropie(claseS);
        Console.WriteLine("Entropy(S) = " + Numar(entropieS));

        // Pentru fiecare atribut: cate documente din fiecare clasa il contin (S_A>0).
        var claseCuAtribut = new Dictionary<string, int>[numarAtribute];
        for (int a = 0; a < numarAtribute; a++)
            claseCuAtribut[a] = new Dictionary<string, int>();

        foreach (Document document in documente)
        {
            foreach (int pozitie in document.Vector.Keys)
                Adauga(claseCuAtribut[pozitie], document.Clasa);
        }

        double[] castig = new double[numarAtribute];
        for (int a = 0; a < numarAtribute; a++)
        {
            // S_A=0 = restul documentelor, cele care nu contin atributul.
            var claseFaraAtribut = new Dictionary<string, int>();
            foreach (var (clasa, numar) in claseS)
                claseFaraAtribut[clasa] = numar - claseCuAtribut[a].GetValueOrDefault(clasa);

            double total = documente.Count;
            double cu = claseCuAtribut[a].Values.Sum();
            double fara = claseFaraAtribut.Values.Sum();

            castig[a] = entropieS - cu / total * Entropie(claseCuAtribut[a])
                                  - fara / total * Entropie(claseFaraAtribut);
        }

        return castig;
    }

    // Entropy(S) = - suma p_i * log2(p_i), unde p_i = procentul din S care apartine clasei i.
    static double Entropie(Dictionary<string, int> numarPeClasa)
    {
        int total = numarPeClasa.Values.Sum();
        double entropie = 0;
        foreach (int numar in numarPeClasa.Values)
        {
            if (numar == 0)
                continue;   // 0 * log2(0) = 0

            double p = (double)numar / total;
            entropie -= p * Math.Log2(p);
        }
        return entropie;
    }

    static void Adauga(Dictionary<string, int> numarPeClasa, string clasa)
    {
        numarPeClasa[clasa] = numarPeClasa.GetValueOrDefault(clasa) + 1;
    }

    // Etapa 1: @attribute cuvant castig, apoi @data copiat neschimbat.
    static void ScrieFisierCuCastig(string fisier, List<string> atribute, double[] castig, List<Document> documente)
    {
        using var scriitor = new StreamWriter(fisier);

        for (int i = 0; i < atribute.Count; i++)
            scriitor.WriteLine("@attribute " + atribute[i] + " " + Numar(castig[i]));

        scriitor.WriteLine("@data");
        foreach (Document document in documente)
            scriitor.WriteLine(document.Linie);
    }

    // Etapa 2: doar atributele pastrate, iar vectorii refacuti pe noile pozitii.
    // Linie: nume # pozitie_noua:frecventa ... # topicuri
    static void ScrieFisierSelectat(string fisier, List<string> atribute, double[] castig,
                                    List<int> pastrate, IEnumerable<Document> documente)
    {
        // Pozitia veche din dictionar -> pozitia noua (0, 1, 2, ...).
        var pozitieNoua = new Dictionary<int, int>();
        foreach (int pozitieVeche in pastrate)
            pozitieNoua[pozitieVeche] = pozitieNoua.Count;

        using var scriitor = new StreamWriter(fisier);

        foreach (int pozitieVeche in pastrate)
            scriitor.WriteLine("@attribute " + atribute[pozitieVeche] + " " + Numar(castig[pozitieVeche]));

        scriitor.WriteLine("@data");
        foreach (Document document in documente)
        {
            var perechi = new List<string>();
            foreach (var (pozitieVeche, frecventa) in document.Vector.OrderBy(p => p.Key))
            {
                if (pozitieNoua.ContainsKey(pozitieVeche))
                    perechi.Add(pozitieNoua[pozitieVeche] + ":" + frecventa);
            }

            scriitor.WriteLine(document.Nume + " # " + string.Join(" ", perechi) + " # " + document.Topicuri);
        }
    }

    // Numarul cu punct zecimal (0.7705), indiferent de limba Windows-ului.
    static string Numar(double valoare)
    {
        return valoare.ToString("0.######", CultureInfo.InvariantCulture);
    }
}
