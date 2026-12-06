using UnityEngine;
using System;
using System.Collections.Generic;
using Random = System.Random;

/// <summary>
/// Generator planszy z LOSOWO rozstawionymi elementami (bez struktury labiryntu).
///
/// Start: board[0, 0] (lewy górny róg), wyjście: board[height-1, width-1] (prawy dolny róg).
///
/// Wartości w tablicy [y, x]:
///   0 = zwykłe pole, 1 = ściana, 2 = pole -5 HP, 3 = pole +5 strachu
///
/// Gwarancje:
///  - liczba NIEZALEŻNYCH tras (nie dzielących pól, poza strefami wokół startu/wyjścia) < maxRoutes,
///  - da się dojść do wyjścia żywym,
///  - nawet NAJLEPSZA trasa kończy się z paskiem (HP - zmęczenie - strach) w przedziale 1..maxRemaining,
///    więc gorsze trasy kończą się śmiercią.
/// </summary>
public static class BoardGenerator
{
    public const int Empty = 0;
    public const int Wall = 1;
    public const int Damage = 2;
    public const int Fear = 3;

    // Zasady gry
    const int MaxHp = 200;
    const int DamageValue = 5;      // pole obrażeń: -5 HP
    const int FearValue = 5;        // pole strachu: +5 strachu
    const int HpPerExtraCost = 10;  // każde -10 HP => krok kosztuje +1 zmęczenia

    static readonly (int dy, int dx)[] Dirs = { (-1, 0), (1, 0), (0, -1), (0, 1) };

    /// <param name="width">Szerokość (min. 2).</param>
    /// <param name="height">Wysokość (min. 2).</param>
    /// <param name="maxRoutes">x – liczba niezależnych tras musi być MNIEJSZA niż x. Min. 2.</param>
    /// <param name="maxRemaining">Ile paska może MAKSYMALNIE zostać na końcu najlepszej trasy (min. 1, zalecane >= 5).</param>
    /// <param name="wallDensity">Minimalny ułamek pól, które mają być ścianami.</param>
    /// <param name="damageDensity">Ułamek wolnych pól z -5 HP rozrzuconych losowo (pułapki-zmyłki).</param>
    /// <param name="fearDensity">Ułamek wolnych pól z +5 strachu rozrzuconych losowo.</param>
    /// <param name="tightenWallChance">Szansa, że przy "dociskaniu" trasy postawiona zostanie ściana zamiast pułapki.</param>
    /// <param name="zoneRadius">Promień strefy wokół startu/wyjścia, w której trasy mogą się łączyć.</param>
    /// <param name="seed">Opcjonalne ziarno losowania.</param>
    public static int[,] Generate(int width, int height, int maxRoutes,
        int maxRemaining = 10,
        double wallDensity = 0.30, double damageDensity = 0.08, double fearDensity = 0.08,
        double tightenWallChance = 0.25, int zoneRadius = 2, int? seed = null)
    {
        if (width < 2 || height < 2)
            throw new ArgumentException("Wymiary muszą być >= 2.");
        if (maxRoutes < 2)
            throw new ArgumentException("maxRoutes musi być >= 2 (zawsze istnieje co najmniej 1 trasa).");
        if (maxRemaining < 1)
            throw new ArgumentException("maxRemaining musi być >= 1.");

        var rng = seed.HasValue ? new Random(seed.Value) : new Random();

        for (int attempt = 0; attempt < 50; attempt++)
        {
            var board = new int[height, width]; // wszystko = Empty (0)

            // 1. Losowe ściany (z limitem tras).
            if (!PlaceWalls(board, rng, maxRoutes, wallDensity, zoneRadius))
                continue;

            // 2. Losowe pułapki-zmyłki po całej planszy.
            PlaceRandomHazards(board, rng, damageDensity, fearDensity);

            // 3. Dociskanie: przeszkody na najlepszej trasie, aż zostanie <= maxRemaining paska.
            if (!Tighten(board, rng, maxRemaining, tightenWallChance))
                continue;

            return board;
        }

        throw new InvalidOperationException(
            "Nie udało się wygenerować planszy – zmień wymiary, zwiększ maxRoutes lub maxRemaining.");
    }

    // ---------- 1. Ściany: losowo, z kontrolą przejścia i liczby tras ----------
    static bool PlaceWalls(int[,] b, Random rng, int maxRoutes, double wallDensity, int zoneRadius)
    {
        int h = b.GetLength(0), w = b.GetLength(1);
        var cells = new List<(int y, int x)>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (!IsStart(y, x) && !IsExit(b, y, x))
                    cells.Add((y, x));
        Shuffle(cells, rng);

        int targetWalls = (int)Math.Round(cells.Count * wallDensity);
        int walls = 0;
        int routes = CountRoutes(b, maxRoutes, zoneRadius);

        foreach (var (y, x) in cells)
        {
            if (walls >= targetWalls && routes < maxRoutes) break;

            b[y, x] = Wall;
            int r = CountRoutes(b, maxRoutes, zoneRadius);

            // Ściana nie może odciąć wyjścia ani wydłużyć drogi ponad siły gracza.
            if (r == 0 || ShortestPathLength(b) >= MaxHp)
            {
                b[y, x] = Empty;
                continue;
            }

            routes = r;
            walls++;
        }

        return routes < maxRoutes;
    }

    // ---------- 2. Pułapki-zmyłki ----------
    static void PlaceRandomHazards(int[,] b, Random rng, double damageDensity, double fearDensity)
    {
        int h = b.GetLength(0), w = b.GetLength(1);
        var cells = new List<(int y, int x)>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (b[y, x] == Empty && !IsStart(y, x) && !IsExit(b, y, x))
                    cells.Add((y, x));
        Shuffle(cells, rng);

        int damageCount = (int)Math.Round(cells.Count * damageDensity);
        int fearCount = (int)Math.Round(cells.Count * fearDensity);

        for (int i = 0; i < cells.Count && i < damageCount + fearCount; i++)
        {
            var (y, x) = cells[i];
            b[y, x] = i < damageCount ? Damage : Fear;
            if (!IsSurvivable(b))
                b[y, x] = Empty;
        }
    }

    // ---------- 3. Dociskanie najlepszej trasy ----------
    /// <summary>
    /// Dopóki najlepsza trasa kończy się z paskiem > maxRemaining, stawia przeszkodę
    /// na losowym polu tej trasy. Gracz musi wtedy przyjąć karę albo obejść – a obejście
    /// też kosztuje. Przeszkoda zostaje tylko, jeśli nadal da się przejść.
    /// </summary>
    static bool Tighten(int[,] b, Random rng, int maxRemaining, double wallChance)
    {
        int h = b.GetLength(0), w = b.GetLength(1);
        var types = new List<int>(3);

        for (int iter = 0; iter < h * w * 4; iter++)
        {
            int remaining = Evaluate(b, out var path);
            if (remaining <= 0) return false;              // nie powinno się zdarzyć
            if (remaining <= maxRemaining) return true;    // gotowe

            var candidates = new List<(int y, int x)>();
            foreach (var c in path)
                if (b[c.y, c.x] == Empty && !IsStart(c.y, c.x) && !IsExit(b, c.y, c.x))
                    candidates.Add(c);
            Shuffle(candidates, rng);

            bool changed = false;
            foreach (var (y, x) in candidates)
            {
                // Kolejność: (czasem) ściana, potem -HP, a strach na końcu jako
                // najdelikatniejszy (zabiera dokładnie 5) – do precyzyjnego dociśnięcia.
                types.Clear();
                if (rng.NextDouble() < wallChance) types.Add(Wall);
                if (rng.Next(2) == 0) types.Add(Damage);
                types.Add(Fear);

                foreach (int type in types)
                {
                    b[y, x] = type;
                    if (Evaluate(b, out _) > 0) { changed = true; break; }
                    b[y, x] = Empty; // za mocno – gracz by nie przeżył
                }
                if (changed) break;
            }

            if (!changed) return false; // nie da się już docisnąć – nowa próba
        }
        return false;
    }

    // ---------- Liczba niezależnych tras (max-flow z podziałem wierzchołków) ----------
    /// <summary>
    /// Zwraca liczbę tras start→wyjście, które nie dzielą żadnego pola poza strefami
    /// wokół startu i wyjścia. Liczy maksymalnie do 'limit'.
    /// </summary>
    public static int CountRoutes(int[,] b, int limit, int zoneRadius)
    {
        int h = b.GetLength(0), w = b.GetLength(1);
        const int Inf = 1 << 20;
        var g = new FlowGraph(2 * h * w);

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (b[y, x] == Wall) continue;
                int id = y * w + x;

                bool inZone = Math.Max(y, x) <= zoneRadius ||
                              Math.Max(h - 1 - y, w - 1 - x) <= zoneRadius;
                g.AddEdge(2 * id, 2 * id + 1, inZone ? Inf : 1);

                foreach (var (dy, dx) in Dirs)
                {
                    int ny = y + dy, nx = x + dx;
                    if (ny < 0 || ny >= h || nx < 0 || nx >= w || b[ny, nx] == Wall) continue;
                    g.AddEdge(2 * id + 1, 2 * (ny * w + nx), Inf);
                }
            }

        return g.MaxFlow(1, 2 * (h * w - 1), limit);
    }

    sealed class FlowGraph
    {
        readonly List<int> to = new List<int>();
        readonly List<int> cap = new List<int>();
        readonly List<int>[] adj;

        public FlowGraph(int n)
        {
            adj = new List<int>[n];
            for (int i = 0; i < n; i++) adj[i] = new List<int>();
        }

        public void AddEdge(int u, int v, int c)
        {
            adj[u].Add(to.Count); to.Add(v); cap.Add(c);
            adj[v].Add(to.Count); to.Add(u); cap.Add(0);
        }

        public int MaxFlow(int s, int t, int limit)
        {
            int flow = 0;
            var prevEdge = new int[adj.Length];
            var queue = new Queue<int>();

            while (flow < limit)
            {
                for (int i = 0; i < prevEdge.Length; i++) prevEdge[i] = -1;
                prevEdge[s] = -2;
                queue.Clear();
                queue.Enqueue(s);

                while (queue.Count > 0 && prevEdge[t] == -1)
                {
                    int u = queue.Dequeue();
                    foreach (int e in adj[u])
                    {
                        int v = to[e];
                        if (cap[e] > 0 && prevEdge[v] == -1)
                        {
                            prevEdge[v] = e;
                            queue.Enqueue(v);
                        }
                    }
                }

                if (prevEdge[t] == -1) break;

                for (int v = t; v != s;)
                {
                    int e = prevEdge[v];
                    cap[e] -= 1;
                    cap[e ^ 1] += 1;
                    v = to[e ^ 1];
                }
                flow++;
            }
            return flow;
        }
    }

    // ---------- Najkrótsza droga (BFS) – liczba kroków ----------
    static int ShortestPathLength(int[,] b)
    {
        int h = b.GetLength(0), w = b.GetLength(1);
        var dist = new int[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                dist[y, x] = -1;

        var q = new Queue<(int y, int x)>();
        dist[0, 0] = 0;
        q.Enqueue((0, 0));

        while (q.Count > 0)
        {
            var (y, x) = q.Dequeue();
            if (y == h - 1 && x == w - 1) return dist[y, x];
            foreach (var (dy, dx) in Dirs)
            {
                int ny = y + dy, nx = x + dx;
                if (ny < 0 || ny >= h || nx < 0 || nx >= w) continue;
                if (b[ny, nx] == Wall || dist[ny, nx] != -1) continue;
                dist[ny, nx] = dist[y, x] + 1;
                q.Enqueue((ny, nx));
            }
        }
        return int.MaxValue;
    }

    // ---------- Ocena planszy: ile paska zostaje na końcu NAJLEPSZEJ trasy ----------
    static int[] _best = new int[0];
    static int[] _parent = new int[0];

    public static bool IsSurvivable(int[,] b) => Evaluate(b, out _) > 0;

    /// <summary>
    /// Zwraca, ile paska (HP - zmęczenie - strach) zostaje na wyjściu przy najlepszej
    /// możliwej trasie (0 = nie da się przejść) oraz tę trasę jako listę pól (y, x).
    /// Pułapka działa przy każdym wejściu na pole.
    /// </summary>
    public static int Evaluate(int[,] b, out List<(int y, int x)> path)
    {
        int h = b.GetLength(0), w = b.GetLength(1);
        int D = MaxHp / DamageValue + 1;
        int F = MaxHp / FearValue + 1;
        int size = h * w * D * F;

        if (_best.Length < size) { _best = new int[size]; _parent = new int[size]; }
        var best = _best;
        var parent = _parent;
        for (int i = 0; i < size; i++) best[i] = int.MaxValue;

        var buckets = new List<int>[MaxHp + 1];

        int Key(int y, int x, int d, int f) => ((y * w + x) * D + d) * F + f;

        int startKey = Key(0, 0, 0, 0);
        best[startKey] = 0;
        parent[startKey] = -1;
        buckets[0] = new List<int> { startKey };

        int bestRemaining = 0, bestKey = -1;

        for (int fatigue = 0; fatigue <= MaxHp; fatigue++)
        {
            var list = buckets[fatigue];
            if (list == null) continue;

            foreach (int key in list)
            {
                if (best[key] != fatigue) continue;

                int f = key % F, t = key / F;
                int d = t % D; t /= D;
                int x = t % w, y = t / w;

                if (y == h - 1 && x == w - 1)
                {
                    int rem = MaxHp - d * DamageValue - fatigue - f * FearValue;
                    if (rem > bestRemaining) { bestRemaining = rem; bestKey = key; }
                    continue; // na wyjściu gra się kończy
                }

                int nFatigue = fatigue + 1 + (d * DamageValue) / HpPerExtraCost;

                foreach (var (dy, dx) in Dirs)
                {
                    int ny = y + dy, nx = x + dx;
                    if (ny < 0 || ny >= h || nx < 0 || nx >= w || b[ny, nx] == Wall) continue;

                    int nd = d, nf = f;
                    if (b[ny, nx] == Damage) nd++;
                    else if (b[ny, nx] == Fear) nf++;

                    int hp = MaxHp - nd * DamageValue;
                    if (hp - nFatigue - nf * FearValue <= 0) continue; // gracz by tu zginął

                    int nk = Key(ny, nx, nd, nf);
                    if (nFatigue < best[nk])
                    {
                        best[nk] = nFatigue;
                        parent[nk] = key;
                        (buckets[nFatigue] ??= new List<int>()).Add(nk);
                    }
                }
            }
        }

        path = new List<(int y, int x)>();
        for (int k = bestKey; k != -1; k = parent[k])
        {
            int cell = k / F / D;
            path.Add((cell / w, cell % w));
        }
        path.Reverse();
        return bestRemaining;
    }

    // ---------- Pomocnicze ----------
    static bool IsStart(int y, int x) => y == 0 && x == 0;
    static bool IsExit(int[,] b, int y, int x) => y == b.GetLength(0) - 1 && x == b.GetLength(1) - 1;

    static void Shuffle<T>(List<T> list, Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    /// <summary>
    /// Zwraca tablicę 0/1 przedstawiającą najlepszą trasę przejścia planszy.
    /// 1 = pole należące do trasy
    /// 0 = pozostałe pola
    /// </summary>
    public static int[,] GetPathMap(int[,] board)
    {
        int height = board.GetLength(0);
        int width = board.GetLength(1);

        int[,] pathMap = new int[height, width];

        int remaining = Evaluate(board, out List<(int y, int x)> path);

        // Brak możliwej trasy
        if (remaining <= 0)
            return pathMap;

        foreach (var (y, x) in path)
        {
            pathMap[y, x] = 1;
        }

        return pathMap;
    }

}

public class CreateGridObjects : MonoBehaviour
{

    public GameObject spikePrefab;
    public GameObject tailPrefab;
    public GameObject wallPrefab;
    public GameObject fearPrefab;
    public GameObject startPrefab;
    public GameObject resetGridObjectPrefab;
    public static Transform SpawnParent;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

        int[,] board = BoardGenerator.Generate(width: 50, height: 10, maxRoutes: 4, maxRemaining: 2, tightenWallChance: 0.05); // 1–3 drogi
        int[,] solve = BoardGenerator.GetPathMap(board);


        int width = board.GetLength(1);
        int height = board.GetLength(0);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool isStartCell = (x == 0 && y == 0);
                bool isEndCell = (x == width - 1 && y == height - 1);
                if (isStartCell || isEndCell)
                    continue;

                if (board[y, x] == BoardGenerator.Wall)
                {
                    Instantiate(wallPrefab, new Vector3(x - 25, 0f, y - 5), Quaternion.Euler(-90f, 0f, 0f), SpawnParent);
                }
                else if (board[y, x] == BoardGenerator.Damage)
                {
                    if (solve[y, x] == 1)
                    {
                        Instantiate(spikePrefab, new Vector3(x - 25, 0f, y - 5), Quaternion.Euler(-90f, 0f, 0f), SpawnParent).AddComponent<Glow>();
                    }
                    else
                    {
                        Instantiate(spikePrefab, new Vector3(x - 25, 0f, y - 5), Quaternion.Euler(-90f, 0f, 0f), SpawnParent);
                    }
                }
                else if (board[y, x] == BoardGenerator.Fear)
                {
                    if (solve[y, x] == 1)
                    {
                        Instantiate(fearPrefab, new Vector3(x - 25, 0f, y - 5), Quaternion.Euler(-90f, 0f, 0f), SpawnParent).AddComponent<Glow>();
                    }
                    else
                    {
                        Instantiate(fearPrefab, new Vector3(x - 25, 0f, y - 5), Quaternion.Euler(-90f, 0f, 0f), SpawnParent);
                    }
                }
                else if (board[y, x] == BoardGenerator.Empty)
                {
                    if (solve[y, x] == 1)
                    {
                        Instantiate(tailPrefab, new Vector3(x - 25, 0f, y - 5), Quaternion.Euler(-90f, 0f, 0f), SpawnParent).AddComponent<Glow>();
                    }
                    else
                    {
                        Instantiate(tailPrefab, new Vector3(x - 25, 0f, y - 5), Quaternion.Euler(-90f, 0f, 0f), SpawnParent);
                    }
                }
            }
        }
    }
}
