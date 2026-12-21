// Provides nav-graph specific for Metroidvania

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tests.AplibTests
{
    public class NavNode2D
    {
        public Vector2 Position;
        public NavNode2D Left;
        public NavNode2D Right;
        public List<NavNode2D> Jumps;

        public NavNode2D(Vector2 position)
        {
            this.Position = position;
        }

        /// <summary>
        /// Link nodeB as the right-neighbour of this node.
        /// </summary>
        public void Link(NavNode2D nodeB)
        {
            this.Right = nodeB;
            nodeB.Left = this;
        }

        public float DistSq(Vector3 p)
        {
            float dx = p.x - this.Position.x;
            float dy = p.y - this.Position.y;
            return dx * dx + dy * dy;
        }

        public float DistSq(NavNode2D nodeB)
        {
            float dx = nodeB.Position.x - this.Position.x;
            float dy = nodeB.Position.y - this.Position.y;
            return dx * dx + dy * dy;
        }
    }

    /// <summary>
    /// Representing a "platform", consisting of nodes with the same y-positions,
    /// and next to each other horizontally. A platform can be tarversed by walking.
    /// </summary>
    public class Platform2D
    {
        public float Y;
        public List<NavNode2D> Nodes = new();

        public Platform2D(float y)
        {
            this.Y = y;
        }

        public void DebugDraw()
        {
            foreach (NavNode2D nd in Nodes)
            {
                Vector3 bottomLeft = new Vector3(nd.Position.x - 0.1f, nd.Position.y - 0.1f, 0);
                MetroidTestUtils.DebugDraw2DSquare(bottomLeft, 0.2f, Color.green, float.PositiveInfinity);
                if (nd.Right != null)
                {
                    Debug.DrawLine(nd.Position, nd.Right.Position, Color.green, float.PositiveInfinity);
                }
            }
        }
    }

    /// <summary>
    /// Navigation graph for Metroidvania. So, the game is a 2D platformer. The nodes in the graph
    /// is organized into "platforms". A platform is a flat horizontal surface. Nodes in the same
    /// platform is navigable by walking. Two platforms are connected if the player can jump from
    /// one to another. The jump-edge is placed in nodes actually, connecting two nodes, one in
    /// each platfrom where the player can jump from and to.
    /// </summary>
     public class MetroidNavGraph : NavGraph<NavNode2D>
    {
        /// <summary>
        /// The paltforms in the map, orderred ascendingly in their y-coordinate.
        /// </summary>
        public List<Platform2D> Platforms = new();
        
        // cached the next-nodes so we don't keep calculating them
        Dictionary<NavNode2D, List<NavNode2D>> _nodeMap = new();

        public List<NavNode2D> Next(NavNode2D node)
        {
            if (! _nodeMap.ContainsKey(node))
            {
                List<NavNode2D> nexts = new List<NavNode2D>();
                _nodeMap.Add(node, nexts);
                if (node.Right != null)
                    nexts.Add(node.Right);
                if (node.Left != null)  nexts.Add(node.Left);
                if (node.Jumps != null) nexts.AddRange(node.Jumps);
            }
            return _nodeMap[node];
        }

        /// <summary>
        /// Heuristic sq-distance between two nodes.
        /// </summary>
        public float Hsqdist(NavNode2D n1, NavNode2D n2)
        {
            return n1.DistSq(n2);
        }
        
        /// <summary>
        /// The actual distance to go from node n1 to its neighbor n2. NOTE that n2
        /// should be a neighbor of n1.
        /// </summary>
        public float Sqdist(NavNode2D n1, NavNode2D n2)
        {
            return n1.DistSq(n2);
        }
        
        private (NavNode2D, NavNode2D, List<NavNode2D>)? _cachedPath = null ;

        /// <summary>
        /// Find a node near to the given position. It is a nide whose distance is
        /// less than the given epsilon.
        /// </summary>
        public NavNode2D GetNearNode(float x, float y, float z, float epsilon)
        {
            Vector3 p = new Vector3(x, y, z);
            epsilon = epsilon * epsilon ;
            foreach (var P in Platforms)
            {
                foreach (var nd in P.Nodes)
                {
                    if (nd.DistSq(p) < epsilon) 
                        return nd;
                }
            }
            return null;
        }

        public List<NavNode2D> CalculatePath(Vector3 p, Vector3 q, float epsilon, bool useCacheIfPossible = true)
        {
            NavNode2D src = GetNearNode(p.x, p.y, p.z, epsilon);
            if (src == null) return null;
            NavNode2D dst = GetNearNode(q.x, q.y, q.z, epsilon);
            if (dst == null) return null;
            return CalculatePath(src,dst,useCacheIfPossible);
        }

        
        /// <summary>
        /// Calculate a path from src to dst node. 
        /// </summary>
        public List<NavNode2D> CalculatePath(NavNode2D src, NavNode2D dst, bool useCacheIfPossible = true)
        {
            if (useCacheIfPossible && _cachedPath.HasValue)
            {
                if (_cachedPath.Value.Item1.Equals(src) && _cachedPath.Value.Item2.Equals(dst))
                {
                    return _cachedPath.Value.Item3;
                }
            }

            List<NavNode2D> path = CalculatePath(src, dst);
            _cachedPath = (src,dst,path);
            return path;
        }

        public void DebugDraw()
        {
            foreach (var p in Platforms)
            {
                p.DebugDraw();
            }
        }

        /// <summary>
        /// Construct a nav-graph for Metroidvania. Pass to this method the "ground"
        /// game-object, which contains the tile-map of all platforms (in a single tile-map).
        /// </summary>
        public static MetroidNavGraph ConstructMetroidNavGraph(GameObject ground)
        {

            MetroidNavGraph navgraph = new ();
            
            Tilemap groundTilemap = ground.GetComponent<Tilemap>();
            // Shrink the bounds tightly around only the currently painted tiles, this should only
            // update ghost-vars of the tilemap
            groundTilemap.CompressBounds();
            BoundsInt bounds = groundTilemap.cellBounds;
            int yMax = bounds.yMax + 1;
            for (int y = bounds.yMin; y < yMax; y++)
            {
                Platform2D currentPlatform = null;
                NavNode2D leftNeighbour = null;
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    Vector3Int cell = new (x, y, 0);
                    Vector3Int cellUnder = cell + new Vector3Int(0,-1,0);
                    Vector3Int cellAbove = cell + new Vector3Int(0,1,0);

                    bool isOccupied = groundTilemap.HasTile(cell);
                    bool isWalkable = !groundTilemap.HasTile(cell) 
                                      && groundTilemap.HasTile(cellUnder)
                                      && !groundTilemap.HasTile(cellAbove) ;
                    // convert cell-coord (local coord to the tilemap) to the world coord system
                    Vector3 cell_ = groundTilemap.CellToWorld(cell);
                    
                    if (isOccupied)
                    {
                        Debug.Log(">> occupied tile: " + cell_);
                        MetroidTestUtils.DebugDraw2DSquare(cell_, 1, Color.red, float.PositiveInfinity);
                    }
                    if (isWalkable)
                    {
                        //Debug.Log(">> walkable tile: " + cell_);
                        Vector2 cellCenter = new Vector2(cell_.x + 0.5f, cell_.y + 0.5f);
                        NavNode2D nd = new NavNode2D(cellCenter);
                        // create a new platform if current-platform is null:
                        if (currentPlatform == null)
                        {
                            currentPlatform = new Platform2D(cellCenter.y);
                            navgraph.Platforms.Add(currentPlatform);
                        }
                        else
                        {
                            // leftNeighbour won't be null either, so we link it to the current node
                            leftNeighbour.Link(nd);
                        }
                        currentPlatform.Nodes.Add(nd);
                        //DebugDraw2DSquare(cell_, Color.blue, 1, float.PositiveInfinity);
                        leftNeighbour = nd;
                    }
                    else
                    {   
                        leftNeighbour = null;
                        currentPlatform = null;
                    }
                }
            }
            return navgraph;
        }
    }
    
}