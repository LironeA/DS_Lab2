using System;
using System.Collections.Generic;
using System.Linq;
using Spectre.Console;

class Program
{
    static int[] parent = Array.Empty<int>();
    static int[] dpIn = Array.Empty<int>();
    static int[] dpOut = Array.Empty<int>();

    static int Main(string[] args)
    {
        try
        {
            if (args.Contains("--stdin"))
            {
                var (n, edges) = ReadTreeFromStdin();
                PrintGraph(n, edges);
                var result = SolveMis(n, edges);
                PrintResult(result);
                Validate(n, edges, result, runBruteforceIfSmall: true);
                Console.WriteLine("SelfCheck=OK");
                return 0;
            }

            RunBuiltInChecks();
            Console.WriteLine("SelfCheck=OK");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"SelfCheck=FAILED: {ex.Message}");
            return 1;
        }
    }

    static (int n, List<(int a, int b)> edges) ReadTreeFromStdin()
    {
        string? line = Console.ReadLine();
        if (line == null) throw new Exception("Expected n");
        int n = int.Parse(line.Trim());
        if (n <= 0) throw new Exception("n must be positive");

        var edges = new List<(int a, int b)>();
        for (int i = 0; i < n - 1; i++)
        {
            string? e = Console.ReadLine();
            if (e == null) throw new Exception("Not enough edges in input");
            var parts = e.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) throw new Exception($"Bad edge line: '{e}'");
            int a = int.Parse(parts[0]);
            int b = int.Parse(parts[1]);
            edges.Add((a, b));
        }

        return (n, edges);
    }

    static void RunBuiltInChecks()
    {
        var tests = new List<(int n, List<(int a, int b)> edges, string name)>();

        tests.Add((
            5,
            new List<(int a, int b)> { (0, 1), (1, 2), (1, 3), (3, 4) },
            "Sample-1"
        ));

        tests.Add((
            7,
            new List<(int a, int b)> { (0, 1), (0, 2), (0, 3), (3, 4), (3, 5), (5, 6) },
            "Sample-2"
        ));

        tests.Add((
            6,
            new List<(int a, int b)> { (0, 1), (1, 2), (2, 3), (3, 4), (4, 5) },
            "Sample-3"
        ));

        var rng = new Random(DateTime.Now.Millisecond);
        for (int i = 0; i < 5; i++)
        {
            int n = rng.Next(8, 17);
            tests.Add((n, GenerateRandomTree(n, rng), $"Random-{i + 1}"));
        }

        foreach (var (n, edges, name) in tests)
        {
            Console.WriteLine($"Test={name}");
            PrintGraph(n, edges);
            var result = SolveMis(n, edges);
            PrintResult(result);
            Validate(n, edges, result, runBruteforceIfSmall: true);
            Console.WriteLine();
        }
    }

    static List<(int a, int b)> GenerateRandomTree(int n, Random rng)
    {
        var edges = new List<(int a, int b)>();
        for (int v = 1; v < n; v++)
        {
            int p = rng.Next(0, v);
            edges.Add((v, p));
        }
        return edges;
    }

    static (int size, List<int> vertices) SolveMis(int n, List<(int a, int b)> edges)
    {
        if (edges.Count != n - 1) throw new Exception($"Expected {n - 1} edges, got {edges.Count}");

        var adj = BuildAdjacency(n, edges);

        parent = Enumerable.Repeat(-1, n).ToArray();
        dpIn = new int[n];
        dpOut = new int[n];

        // Iterative DFS to get rooted tree order, then process in reverse (postorder).
        var order = new List<int>(n);
        var stack = new Stack<int>();
        stack.Push(0);
        parent[0] = -2;

        while (stack.Count > 0)
        {
            int u = stack.Pop();
            order.Add(u);
            foreach (int v in adj[u])
            {
                if (v == parent[u]) continue;
                parent[v] = u;
                stack.Push(v);
            }
        }

        if (order.Count != n) throw new Exception("Input graph is not a connected tree");

        for (int i = order.Count - 1; i >= 0; i--)
        {
            int u = order[i];
            int inValue = 1;
            int outValue = 0;

            foreach (int v in adj[u])
            {
                if (v == parent[u]) continue;
                inValue += dpOut[v];
                outValue += Math.Max(dpIn[v], dpOut[v]);
            }

            dpIn[u] = inValue;
            dpOut[u] = outValue;
        }

        var picked = new List<int>();
        Reconstruct(0, take: dpIn[0] >= dpOut[0], adj, picked);
        picked.Sort();

        return (Math.Max(dpIn[0], dpOut[0]), picked);
    }

    static List<int>[] BuildAdjacency(int n, List<(int a, int b)> edges)
    {
        var adj = new List<int>[n];
        for (int i = 0; i < n; i++) adj[i] = new List<int>();

        foreach (var (a, b) in edges)
        {
            if (a < 0 || a >= n || b < 0 || b >= n) throw new Exception($"Edge out of range: {a} {b}");
            adj[a].Add(b);
            adj[b].Add(a);
        }

        return adj;
    }

    static void Reconstruct(int u, bool take, List<int>[] adj, List<int> picked)
    {
        if (take) picked.Add(u);

        foreach (int v in adj[u])
        {
            if (v == parent[u]) continue;
            if (take)
            {
                Reconstruct(v, take: false, adj, picked);
            }
            else
            {
                Reconstruct(v, take: dpIn[v] >= dpOut[v], adj, picked);
            }
        }
    }

    static void Validate(int n, List<(int a, int b)> edges, (int size, List<int> vertices) result, bool runBruteforceIfSmall)
    {
        if (result.vertices.Count != result.size)
            throw new Exception($"Mismatch: MISSize={result.size}, but picked {result.vertices.Count} vertices");

        var chosen = new bool[n];
        foreach (int v in result.vertices)
        {
            if (v < 0 || v >= n) throw new Exception($"Vertex out of range in result: {v}");
            if (chosen[v]) throw new Exception($"Duplicate vertex in result: {v}");
            chosen[v] = true;
        }

        foreach (var (a, b) in edges)
        {
            if (chosen[a] && chosen[b])
                throw new Exception($"Not independent: edge ({a},{b}) has both endpoints in MIS");
        }

        int expected = Math.Max(dpIn[0], dpOut[0]);
        if (result.size != expected)
            throw new Exception($"Size mismatch with DP root value: got {result.size}, expected {expected}");

        if (runBruteforceIfSmall && n <= 18)
        {
            int brute = BruteForceMisSize(n, edges);
            if (result.size != brute)
                throw new Exception($"Bruteforce mismatch: got {result.size}, expected {brute}");
        }
    }

    static int BruteForceMisSize(int n, List<(int a, int b)> edges)
    {
        int best = 0;
        int total = 1 << n;

        for (int mask = 0; mask < total; mask++)
        {
            bool ok = true;
            foreach (var (a, b) in edges)
            {
                bool inA = ((mask >> a) & 1) != 0;
                bool inB = ((mask >> b) & 1) != 0;
                if (inA && inB)
                {
                    ok = false;
                    break;
                }
            }

            if (!ok) continue;

            int bits = 0;
            int x = mask;
            while (x != 0)
            {
                x &= x - 1;
                bits++;
            }

            if (bits > best) best = bits;
        }

        return best;
    }

    static void PrintResult((int size, List<int> vertices) result)
    {
        Console.WriteLine($"MISSize={result.size}");
        Console.WriteLine($"Vertices={string.Join(" ", result.vertices)}");
    }

    static void PrintGraph(int n, List<(int a, int b)> edges)
    {
        var adj = BuildAdjacency(n, edges);
        for (int i = 0; i < n; i++) adj[i].Sort();

        AnsiConsole.Write(new Rule($"[yellow]Graph n={n}, m={edges.Count}[/]").LeftJustified());
        var edgeRows = edges
            .Select(e => (a: Math.Min(e.a, e.b), b: Math.Max(e.a, e.b)))
            .OrderBy(e => e.a)
            .ThenBy(e => e.b)
            .Select(e => $"{e.a}-{e.b}");
        Console.WriteLine($"Edges: {string.Join(", ", edgeRows)}");

        var tree = new Tree("[deepskyblue1]0[/]");
        AddTreeChildren(tree, 0, -1, adj);

        AnsiConsole.Write(tree);

        for (int i = 0; i < n; i++)
        {
            Console.WriteLine($"Adj[{i}]={string.Join(" ", adj[i])}");
        }
    }

    static void AddTreeChildren(TreeNode node, int u, int p, List<int>[] adj)
    {
        foreach (int v in adj[u])
        {
            if (v == p) continue;
            var child = node.AddNode($"[white]{v}[/]");
            AddTreeChildren(child, v, u, adj);
        }
    }

    static void AddTreeChildren(Tree tree, int u, int p, List<int>[] adj)
    {
        foreach (int v in adj[u])
        {
            if (v == p) continue;
            var child = tree.AddNode($"[white]{v}[/]");
            AddTreeChildren(child, v, u, adj);
        }
    }
}
