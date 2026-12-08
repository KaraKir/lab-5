using System;
using System.Collections.Generic;
using System.Linq;

namespace lab_5
{
    public class GraphState
    {
        public HashSet<Node> VisitedNodes { get; set; } = new HashSet<Node>();
        public HashSet<Node> MSTNodes { get; set; } = new HashSet<Node>();
        public HashSet<Edge> HighlightedEdges { get; set; } = new HashSet<Edge>();
        public string Description { get; set; } = "";
    }

    public static class Algorithms
    {
        public static List<GraphState> BFS(Graph graph, Node startNode)
        {
            var states = new List<GraphState>();
            Queue<Node> queue = new Queue<Node>();
            HashSet<Node> visited = new HashSet<Node>();

            queue.Enqueue(startNode);
            visited.Add(startNode);

            states.Add(new GraphState { VisitedNodes = new HashSet<Node>(visited), Description = $"Инициализация: начинаем с вершины {startNode.Name}. Добавляем её в очередь." });

            int step = 1;
            while (queue.Count > 0)
            {
                Node current = queue.Dequeue();
                var state = new GraphState { VisitedNodes = new HashSet<Node>(visited) };
                state.Description = $"Шаг {step++}: Извлекаем {current.Name} из очереди.";

                var edgesOfCurrent = graph.IsDirected
                    ? graph.Edges.Where(e => e.From == current).ToList()
                    : graph.Edges.Where(e => e.From == current || e.To == current).ToList();

                foreach (var edge in edgesOfCurrent)
                {
                    Node neighbor = edge.From == current ? edge.To : edge.From;
                    if (!visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                        state.Description += $"\n -> Найден сосед {neighbor.Name} (вес {edge.Weight}). Добавляем в очередь.";
                    }
                }
                state.VisitedNodes = new HashSet<Node>(visited);
                states.Add(state);
            }
            states.Add(new GraphState { VisitedNodes = new HashSet<Node>(visited), Description = "Обход в ширину завершен." });
            return states;
        }

        public static List<GraphState> DFS(Graph graph, Node startNode)
        {
            var states = new List<GraphState>();
            HashSet<Node> visited = new HashSet<Node>();
            int step = 1;

            void DFS_Recursive(Node node, string reason)
            {
                visited.Add(node);
                states.Add(new GraphState { VisitedNodes = new HashSet<Node>(visited), Description = $"Шаг {step++}: {reason} -> Заходим в {node.Name}." });

                var edgesOfCurrent = graph.IsDirected
                    ? graph.Edges.Where(e => e.From == node).ToList()
                    : graph.Edges.Where(e => e.From == node || e.To == node).ToList();

                var neighbors = edgesOfCurrent
                    .Select(e => new { Node = e.From == node ? e.To : e.From, Edge = e })
                    .OrderBy(x => x.Edge.Weight)
                    .ToList();

                foreach (var item in neighbors)
                {
                    if (!visited.Contains(item.Node))
                    {
                        DFS_Recursive(item.Node, $"Из {node.Name} по ребру (вес {item.Edge.Weight})");
                    }
                }
            }

            DFS_Recursive(startNode, "Стартовая вершина");
            states.Add(new GraphState { VisitedNodes = new HashSet<Node>(visited), Description = "Обход в глубину завершен." });
            return states;
        }

        public static List<GraphState> KruskalMST(Graph graph)
        {
            var states = new List<GraphState>();

            var sortedEdges = graph.Edges.OrderBy(e => e.Weight).ToList();
            var parent = new Dictionary<Node, Node>();
            var mstEdges = new HashSet<Edge>();
            var mstNodes = new HashSet<Node>();
            int step = 1;

            foreach (var node in graph.Nodes) parent[node] = node;

            Node Find(Node node)
            {
                if (parent[node] == node) return node;
                return Find(parent[node]);
            }

            void Union(Node n1, Node n2) => parent[Find(n1)] = Find(n2);

            states.Add(new GraphState { Description = "Шаг 0: Сортируем все ребра по возрастанию веса." });

            foreach (var edge in sortedEdges)
            {
                var state = new GraphState { MSTNodes = new HashSet<Node>(mstNodes), HighlightedEdges = new HashSet<Edge>(mstEdges) };

                if (Find(edge.From) != Find(edge.To))
                {
                    Union(edge.From, edge.To);
                    mstEdges.Add(edge);
                    mstNodes.Add(edge.From);
                    mstNodes.Add(edge.To);
                    state.Description = $"Шаг {step++}: Ребро {edge.From.Name}-{edge.To.Name} (вес {edge.Weight}) добавлено.";
                    state.MSTNodes = new HashSet<Node>(mstNodes);
                    state.HighlightedEdges = new HashSet<Edge>(mstEdges);
                }
                else
                {
                    state.Description = $"Шаг {step++}: Ребро {edge.From.Name}-{edge.To.Name} (вес {edge.Weight}) образует цикл, пропущено.";
                }
                states.Add(state);
            }
            states.Add(new GraphState { MSTNodes = new HashSet<Node>(mstNodes), HighlightedEdges = new HashSet<Edge>(mstEdges), Description = "MST построено." });
            return states;
        }

        public static List<GraphState> MaxFlow(Graph graph, Node source, Node sink)
        {
            var states = new List<GraphState>();
            foreach (var edge in graph.Edges) edge.Flow = 0;
            int maxFlow = 0;
            int step = 1;

            states.Add(new GraphState { Description = $"Инициализация: ищем поток из {source.Name} в {sink.Name}." });

            while (true)
            {
                var parentMap = new Dictionary<Node, Edge>();
                var queue = new Queue<Node>();
                queue.Enqueue(source);
                var visited = new HashSet<Node> { source };
                var pathEdges = new HashSet<Edge>();

                bool pathFound = false;
                while (queue.Count > 0)
                {
                    var current = queue.Dequeue();
                    if (current == sink) { pathFound = true; break; }

                    foreach (var edge in graph.Edges.Where(e => e.From == current && e.Capacity - e.Flow > 0))
                    {
                        if (!visited.Contains(edge.To)) { visited.Add(edge.To); parentMap[edge.To] = edge; queue.Enqueue(edge.To); }
                    }
                    foreach (var edge in graph.Edges.Where(e => e.To == current && e.Flow > 0))
                    {
                        if (!visited.Contains(edge.From)) { visited.Add(edge.From); parentMap[edge.From] = edge; queue.Enqueue(edge.From); }
                    }
                }

                if (!pathFound) break;

                int pathFlow = int.MaxValue;
                Node curr = sink;
                while (curr != source)
                {
                    var edge = parentMap[curr];
                    pathEdges.Add(edge);
                    if (edge.To == curr) { pathFlow = Math.Min(pathFlow, edge.Capacity - edge.Flow); curr = edge.From; }
                    else { pathFlow = Math.Min(pathFlow, edge.Flow); curr = edge.To; }
                }

                if (pathFlow == int.MaxValue || pathFlow <= 0) break;

                var state = new GraphState { VisitedNodes = new HashSet<Node>(visited), HighlightedEdges = pathEdges };
                state.Description = $"Шаг {step++}: Найден путь с пропускной способностью {pathFlow}.";
                states.Add(state);

                curr = sink;
                while (curr != source)
                {
                    var edge = parentMap[curr];
                    if (edge.To == curr) { edge.Flow += pathFlow; curr = edge.From; }
                    else { edge.Flow -= pathFlow; curr = edge.To; }
                }
                maxFlow += pathFlow;
            }
            states.Add(new GraphState { Description = $"Поиск завершен. Максимальный поток равен {maxFlow}." });
            return states;
        }

        public static List<GraphState> Dijkstra(Graph graph, Node startNode, Node endNode)
        {
            var states = new List<GraphState>();
            var dist = new Dictionary<Node, int>();
            var prev = new Dictionary<Node, Edge>();
            var visited = new HashSet<Node>();
            var pq = new SortedSet<Tuple<int, Node>>(Comparer<Tuple<int, Node>>.Create((a, b) => a.Item1 != b.Item1 ? a.Item1.CompareTo(b.Item1) : a.Item2.Name.CompareTo(b.Item2.Name)));

            foreach (var n in graph.Nodes)
            {
                dist[n] = int.MaxValue;
                prev[n] = null;
            }
            dist[startNode] = 0;
            pq.Add(Tuple.Create(0, startNode));

            states.Add(new GraphState { Description = $"Инициализация: кратчайший путь из {startNode.Name} в {endNode.Name}." });

            while (pq.Count > 0)
            {
                var currentPair = pq.Min;
                pq.Remove(currentPair);
                Node current = currentPair.Item2;

                if (visited.Contains(current)) continue;
                visited.Add(current);

                var state = new GraphState { VisitedNodes = new HashSet<Node>(visited) };
                state.Description = $"Шаг: Извлекаем {current.Name} с расстоянием {dist[current]}.";

                if (current == endNode)
                {
                    state.Description += "\n -> Достигнут конечный пункт!";
                    states.Add(state);
                    break;
                }

                var edgesOfCurrent = graph.IsDirected
                    ? graph.Edges.Where(e => e.From == current).ToList()
                    : graph.Edges.Where(e => e.From == current || e.To == current).ToList();

                foreach (var edge in edgesOfCurrent)
                {
                    Node neighbor = edge.From == current ? edge.To : edge.From;
                    if (visited.Contains(neighbor)) continue;

                    int newDist = dist[current] + edge.Weight;
                    if (newDist < dist[neighbor])
                    {
                        dist[neighbor] = newDist;
                        prev[neighbor] = edge;
                        pq.Add(Tuple.Create(newDist, neighbor));
                        state.Description += $"\n -> Путь до {neighbor.Name} через {current.Name}. Расстояние = {newDist}.";
                    }
                }
                states.Add(state);
            }

            var pathEdges = new HashSet<Edge>();
            Node cur = endNode;
            while (cur != startNode && prev[cur] != null)
            {
                var edge = prev[cur];
                pathEdges.Add(edge);
                cur = edge.From == cur ? edge.To : edge.From;
            }

            if (dist[endNode] == int.MaxValue)
            {
                states.Add(new GraphState { Description = "Путь не найден." });
            }
            else
            {
                states.Add(new GraphState { HighlightedEdges = pathEdges, VisitedNodes = new HashSet<Node>(visited), Description = $"Поиск завершен. Кратчайшее расстояние: {dist[endNode]}." });
            }

            return states;
        }
    }
}