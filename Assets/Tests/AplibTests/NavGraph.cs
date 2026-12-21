using System.Collections.Generic;

// provide generic interface for navigation graph and a default pathfinding (A*)

namespace Tests.AplibTests
{
    /// <summary>
    /// Representing a navigation graph. Such a graph consists of nodes and
    /// edges (usually directional) between them. 
    /// </summary>
    public interface NavGraph<Node>
    {
        /// <summary>
        /// Return the nodes connected to n; n is connected to k means that there
        /// is a difect edge from n to k in the underlying navigation graph.
        /// </summary>
        public List<Node> Next(Node n);

        /// <summary>
        /// Return the square of the distance from node n1 to its <b>neighbour</b> n2. Note
        /// that the square of the distance can be calculated more efficiently. The
        /// actual distance, if needed, can be obtained by applying sq-root (expensive).
        /// </summary>
        public float Sqdist(Node n1, Node n2);

        /// <summary>
        /// Return the square of the <b>heuristic</b> distance from node n1 to its neighbour n2. The
        /// actual distance, if needed, can be obtained by applying sq-root (expensive). Pathfinding
        /// algorithms such as A* make use of heuristic distance.
        /// </summary>
        public float Hsqdist(Node n1, Node n2);

        /// <summary>
        /// Find a node near to the given position (given as x,y,z). It is a node whose distance is
        /// less than the given epsilon.
        /// </summary>
        public NavNode2D GetNearNode(float x, float y, float z, float epsilon);

        /// <summary>
        /// Calculate a path from src to dst node. The method provides a default implementation
        /// using A*.
        /// </summary>
        public List<Node> CalculatePath(Node src, Node dst)
        {
            List<Node> path = new();
            if (dst.Equals(src)) return path;

            PriorityQueue<Node, float> openSet = new();
            Dictionary<Node, Node> cameFrom = new();
            Dictionary<Node, float> gscore = new();
            Dictionary<Node, float> f_score = new();
            gscore.Add(src, 0);
            float f = Hsqdist(src, dst);
            f_score.Add(src,f);
            openSet.Enqueue(src,f);
            
            // add this to keep track nodes that have been processed before, so its duplicates
            // with higher f-value won't be processed 
            HashSet<Node> closedSet = new();

            while (openSet.Count > 0)
            {
                Node current = openSet.Dequeue();
                
                
                // Mark current as processed. BUT, if we already processed this node before,
                // that must have been via a shorter path. We can then skip this stale duplicate
                if (!closedSet.Add(current))
                {  
                    continue;
                }

                if (current.Equals(dst))
                {
                    // found the destination node! Reconstruct the path by following cameFrom
                    path.Add(current);
                    while (cameFrom.ContainsKey(current))
                    {
                        current = cameFrom[current];
                        path.Add(current);
                    }
                    path.Reverse();
                    return path;
                }

                foreach (var nd in Next(current))
                {
                    float tentative_g = gscore[current] + Sqdist(current,nd);
                    float g = float.PositiveInfinity;
                    if (gscore.ContainsKey(nd)) g = gscore[nd];
                    if (tentative_g < g)
                    {   // the path via current to nd is shorter that previously recorded path to nd
                        // update the tracking to reflect this:
                        gscore[nd]   = tentative_g;
                        f = tentative_g + Hsqdist(nd,dst);
                        f_score[nd] = f;
                        cameFrom[nd] = current;
                        // we just add nd to openSet ... potentially duplicating it.
                        // Note that the one with smaller f will be sorted ahead in the 
                        // priority queue, and hence processed first. The closed-set tracking will
                        // make sure that duplicates with higher cost/f will be ignored anyway
                        openSet.Enqueue(nd,f);
                    }
                }
            }
            // if we come to this point, then there is no path from src to dest
            return null;
        }
    }
}