using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace lab_5
{
    public class Node
    {
        public string Name { get; set; } = string.Empty;
        public PointF Position { get; set; }
        public bool IsVisited { get; set; } = false;
        public bool IsInMST { get; set; } = false;

        public Node(string name, float x, float y)
        {
            Name = name;
            Position = new PointF(x, y);
        }

        public override string ToString() => Name;
    }

    public class Edge
    {
        public Node From { get; set; }
        public Node To { get; set; }
        public int Weight { get; set; }
        public int Capacity { get; set; }
        public int Flow { get; set; }
        public bool IsHighlighted { get; set; } = false;

        public Edge(Node from, Node to, int weight = 1)
        {
            From = from;
            To = to;
            Weight = weight;
            Capacity = weight;
            Flow = 0;
        }
    }

    public class Graph
    {
        public List<Node> Nodes { get; set; } = new List<Node>();
        public List<Edge> Edges { get; set; } = new List<Edge>();
        public bool IsDirected { get; set; } = false;

        public void ClearVisualStates()
        {
            foreach (var n in Nodes) { n.IsVisited = false; n.IsInMST = false; }
            foreach (var e in Edges) { e.IsHighlighted = false; }
        }

        public bool IsReachable(Node start, Node end)
        {
            var visited = new HashSet<Node>();
            var queue = new Queue<Node>();
            queue.Enqueue(start);
            visited.Add(start);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current == end) return true;

                var outgoing = IsDirected
                    ? Edges.Where(e => e.From == current).Select(e => e.To)
                    : Edges.Where(e => e.From == current || e.To == current).Select(e => e.From == current ? e.To : e.From);

                foreach (var neighbor in outgoing)
                {
                    if (!visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                    }
                }
            }
            return false;
        }
    }

    public class SerializableGraph
    {
        public bool IsDirected { get; set; }
        public List<SerializableNode> Nodes { get; set; } = new List<SerializableNode>();
        public List<SerializableEdge> Edges { get; set; } = new List<SerializableEdge>();
    }

    public class SerializableNode
    {
        public string Name { get; set; } = string.Empty;
        public float X { get; set; }
        public float Y { get; set; }
    }

    public class SerializableEdge
    {
        public string FromName { get; set; } = string.Empty;
        public string ToName { get; set; } = string.Empty;
        public int Weight { get; set; }
    }
}