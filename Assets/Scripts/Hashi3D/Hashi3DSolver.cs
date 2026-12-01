using System;
using System.Collections.Generic;
using UnityEngine;

// Trabaja con una copia del tablero; no accede a objetos de Unity desde el hilo de búsqueda.
public sealed class Hashi3DSolver
{
    public enum Outcome { NoSolution, Unique, Multiple, SearchLimit }
    public struct Node { public Vector3Int position; public int clue; }
    public struct Edge
    {
        public int a, b, axis, count;
        public Edge(int a, int b, int axis, int count = 0) { this.a=a; this.b=b; this.axis=axis; this.count=count; }
    }
    public sealed class Result { public Outcome outcome; public List<Edge> solution; }
    private readonly List<Node> nodes;
    private readonly List<Edge> edges = new List<Edge>();
    private List<int>[] incident, crossing;
    private int remaining;
    private bool limitHit;
    private int[] first;

    private Hashi3DSolver(List<Node> snapshot) { nodes = snapshot; }
    public static Result FindUnique(List<Node> snapshot, int budget)
    {
        if (snapshot == null || snapshot.Count < 2 || budget < 1)
            return new Result { outcome=Outcome.NoSolution };
        var s = new Hashi3DSolver(snapshot);
        return s.Solve(budget);
    }
    private Result Solve(int budget)
    {
        var index = new Dictionary<Vector3Int,int>();
        for (int i=0; i<nodes.Count; i++)
        {
            if (nodes[i].clue < 1 || nodes[i].clue > 12 || index.ContainsKey(nodes[i].position))
                return new Result { outcome=Outcome.NoSolution };
            index.Add(nodes[i].position,i);
        }
        // Cada pareja solo puede ser conectada si no hay otra isla intermedia.
        for (int i=0; i<nodes.Count; i++) for (int axis=1; axis<=3; axis++)
        {
            int nearest=-1, distance=int.MaxValue;
            for (int j=0; j<nodes.Count; j++)
            {
                Vector3Int d=nodes[j].position-nodes[i].position;
                bool aligned=axis==1 ? d.x>0 && d.y==0 && d.z==0 : axis==2 ? d.y>0 && d.x==0 && d.z==0 : d.z>0 && d.x==0 && d.y==0;
                int length=axis==1 ? d.x : axis==2 ? d.y : d.z;
                if(aligned && length<distance) { nearest=j; distance=length; }
            }
            if(nearest>=0) edges.Add(new Edge(i,nearest,axis));
        }
        incident=new List<int>[nodes.Count]; crossing=new List<int>[edges.Count];
        for(int i=0;i<incident.Length;i++) incident[i]=new List<int>();
        for(int i=0;i<edges.Count;i++) { crossing[i]=new List<int>(); incident[edges[i].a].Add(i); incident[edges[i].b].Add(i); }
        for(int i=0;i<edges.Count;i++) for(int j=0;j<i;j++)
            if(Crosses(edges[i],edges[j])) { crossing[i].Add(j); crossing[j].Add(i); }
        remaining=budget; var domains=new int[edges.Count];
        for(int i=0;i<domains.Length;i++) domains[i]=7;
        int count=Search(domains);
        var result=new Result { outcome=limitHit ? Outcome.SearchLimit : count==0 ? Outcome.NoSolution : count==1 ? Outcome.Unique : Outcome.Multiple };
        if(result.outcome==Outcome.Unique)
        {
            result.solution=new List<Edge>();
            for(int i=0;i<edges.Count;i++) { Edge e=edges[i]; e.count=Min(first[i]); if(e.count>0) result.solution.Add(e); }
        }
        return result;
    }
    private bool Crosses(Edge e, Edge f)
    {
        if(e.axis==f.axis) return false;
        Vector3Int a=nodes[e.a].position, b=nodes[e.b].position;
        Vector3Int c=nodes[f.a].position, d=nodes[f.b].position;
        // Dos segmentos se cruzan si comparten una intersección interior.
        int length=e.axis==1 ? b.x-a.x : e.axis==2 ? b.y-a.y : b.z-a.z;
        Vector3Int step=e.axis==1 ? Vector3Int.right : e.axis==2 ? Vector3Int.up : new Vector3Int(0,0,1);
        for(int k=1;k<length;k++)
        {
            Vector3Int p=a+step*k;
            if(f.axis==1 && p.y==c.y && p.z==c.z && p.x>c.x && p.x<d.x) return true;
            if(f.axis==2 && p.x==c.x && p.z==c.z && p.y>c.y && p.y<d.y) return true;
            if(f.axis==3 && p.x==c.x && p.y==c.y && p.z>c.z && p.z<d.z) return true;
        }
        return false;
    }
    private int Search(int[] domains)
    {
        if(remaining--<=0) { limitHit=true; return 0; }
        if(!Propagate(domains) || !CanConnect(domains)) return 0;
        int chosen=-1,best=4;
        for(int i=0;i<domains.Length;i++) { int n=BitCount(domains[i]); if(n>1 && n<best) { chosen=i; best=n; } }
        if(chosen<0) { if(first==null) first=(int[])domains.Clone(); return 1; }
        int solutions=0;
        for(int k=0;k<=2;k++) if((domains[chosen] & (1<<k))!=0)
        {
            var copy=(int[])domains.Clone(); copy[chosen]=1<<k; solutions+=Search(copy);
            if(limitHit || solutions>=2) return Math.Min(solutions,2);
        }
        return solutions;
    }
    private bool Propagate(int[] domains)
    {
        bool changed;
        do
        {
            changed=false;
            for(int n=0;n<nodes.Count && !changed;n++)
            {
                int min=0,max=0;
                foreach(int e in incident[n]) { min+=Min(domains[e]); max+=Max(domains[e]); }
                if(min>nodes[n].clue || max<nodes[n].clue) return false;
                foreach(int e in incident[n])
                {
                    int allowed=0;
                    for(int k=0;k<=2;k++) if((domains[e] & (1<<k))!=0 && min-Min(domains[e])+k<=nodes[n].clue && max-Max(domains[e])+k>=nodes[n].clue) allowed|=1<<k;
                    if(allowed==0) return false;
                    if(allowed!=domains[e]) { domains[e]=allowed; changed=true; break; }
                }
            }
            if(changed) continue;
            for(int e=0;e<edges.Count && !changed;e++) if((domains[e]&1)==0)
                foreach(int other in crossing[e])
                {
                    if((domains[other]&1)==0) return false;
                    if(domains[other]!=1) { domains[other]=1; changed=true; break; }
                }
        } while(changed);
        return true;
    }
    private bool CanConnect(int[] domains)
    {
        var visited=new bool[nodes.Count]; var q=new Queue<int>(); visited[0]=true; q.Enqueue(0); int seen=1;
        while(q.Count>0)
        {
            int n=q.Dequeue();
            foreach(int i in incident[n]) if((domains[i]&6)!=0)
            {
                Edge e=edges[i]; int other=e.a==n ? e.b : e.a;
                if(!visited[other]) { visited[other]=true; seen++; q.Enqueue(other); }
            }
        }
        return seen==nodes.Count;
    }
    private static int Min(int mask) { return (mask&1)!=0 ? 0 : (mask&2)!=0 ? 1 : 2; }
    private static int Max(int mask) { return (mask&4)!=0 ? 2 : (mask&2)!=0 ? 1 : 0; }
    private static int BitCount(int mask) { return (mask&1)+((mask>>1)&1)+((mask>>2)&1); }
}
