using System;
using System.Collections.Generic;
using System.Threading;

// Solo datos: se ejecuta fuera del hilo principal. Cada cambio se conserva
// exclusivamente si el verificador demuestra que sigue habiendo una solución.
public static class Hashi3DPuzzleBuilder
{
    public sealed class BuildResult
    {
        public List<Hashi3DSolver.Node> nodes;
        public Hashi3DSolver.Result proof;
    }
    public static BuildResult Build(List<Hashi3DSolver.Node> nodes, List<Hashi3DSolver.Edge> edges, int seed, int budget, CancellationToken cancel)
    {
        var random=new System.Random(seed);
        var proof=Hashi3DSolver.FindUnique(nodes,budget);
        if(proof.outcome!=Hashi3DSolver.Outcome.Unique) return null;
        var order=new List<int>();
        for(int i=0;i<edges.Count;i++) order.Add(i);
        for(int i=order.Count-1;i>0;i--) { int j=random.Next(i+1); int t=order[i]; order[i]=order[j]; order[j]=t; }
        // Partimos de conexiones dobles. Quitamos líneas sin perder unicidad.
        // La conectividad y la ausencia de cruces se comprueban en el solver.
        foreach(int i in order)
        {
            cancel.ThrowIfCancellationRequested();
            var edge=edges[i];
            if(edge.count!=2) continue;
            Change(nodes,edge,-1);
            var candidate=Hashi3DSolver.FindUnique(nodes,budget);
            if(candidate.outcome==Hashi3DSolver.Outcome.Unique) { edge.count=1; edges[i]=edge; proof=candidate; }
            else Change(nodes,edge,1);
        }
        // Algunos puentes simples también pueden retirarse, siempre con prueba.
        foreach(int i in order)
        {
            cancel.ThrowIfCancellationRequested();
            var edge=edges[i];
            if(edge.count!=1 || random.NextDouble()>=0.35) continue;
            Change(nodes,edge,-1);
            var candidate=Hashi3DSolver.FindUnique(nodes,budget);
            if(candidate.outcome==Hashi3DSolver.Outcome.Unique) { edge.count=0; edges[i]=edge; proof=candidate; }
            else Change(nodes,edge,1);
        }
        return new BuildResult { nodes=nodes, proof=proof };
    }
    private static void Change(List<Hashi3DSolver.Node> nodes, Hashi3DSolver.Edge edge, int amount)
    {
        var a=nodes[edge.a]; a.clue+=amount; nodes[edge.a]=a;
        var b=nodes[edge.b]; b.clue+=amount; nodes[edge.b]=b;
    }
}
