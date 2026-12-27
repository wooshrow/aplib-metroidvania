// Provides nav-graph specific for Metroidvania

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tests.AplibTests
{
    public class NavNode2D
    {
        public Vector2 Position;
        
        /// <summary>
        /// The left neighbour of this node.
        /// </summary>
        public NavNode2D Left;
        
        /// <summary>
        /// The right neighbour of this node.
        /// </summary>
        public NavNode2D Right;
        
        /// <summary>
        /// Nodes that can be reached from this node by jumping. Note that jumping is directional.
        /// If we can jump from n1 to n2, it does not necessarily mean that we can also jump from
        /// nw to n1.
        /// </summary>
        public List<NavNode2D> Jumps;

        public NavNode2D(Vector2 position)
        {
            this.Position = position;
        }

        /// <summary>
        /// Link nodeB as the right-neighbour of this node.
        /// </summary>
        public void LinkRight(NavNode2D nodeB)
        {
            this.Right = nodeB;
            nodeB.Left = this;
        }

        /// <summary>
        /// Add a jump-link from this node to nodeB. Note that this does NOT add
        /// a jumpink from nodeB back to this node. Jumps are not always bi-directional.
        /// </summary>
        public void LinkJump(NavNode2D nodeB)
        {
            if (Jumps == null)
                Jumps = new List<NavNode2D>();
            if (! Jumps.Contains(nodeB))
                Jumps.Add(nodeB);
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

        public NavNode2D LeftEnd()
        {
            return Nodes[0];
        }

        public NavNode2D RightEnd()
        {
            return Nodes[Nodes.Count - 1];
        }

        /// <summary>
        /// Link platform P2 to this platform through jumps. P2 is on the left
        /// of this platform.
        /// </summary>
        public void LinkLeft(Platform2D P2)
        {
            NavNode2D left = LeftEnd();
            NavNode2D p2Right = P2.RightEnd();
            foreach (var nd in P2.Nodes)
            {
                // jump-link those nodes in P2, from where we can jump to the left corner of this platform
                if (JumpCalc.CanBeJumped(nd, left))
                {
                    nd.LinkJump(left);
                }
            }

            foreach (var nd in Nodes)
            {
                //Debug.Log(("nd " + nd.Position + " --> ") + p2Right.Position);
                // jump-link those nodes in this platform, from where we can jump to the righ corner of P2
                if (JumpCalc.CanBeJumped(nd, p2Right))
                {
                    //Debug.Log(" can jump");
                    nd.LinkJump(p2Right);
                }
            }
        }

        /// <summary>
        /// Check if P is above this platform, and overlaps this platform.
        /// </summary>
        public bool OverlapedBy(Platform2D P)
        {
            NavNode2D pL = P.LeftEnd();
            NavNode2D pR = P.RightEnd();
            NavNode2D L = P.LeftEnd();
            NavNode2D R = P.RightEnd();
            return L.Position.y + 1 < pL.Position.y &&
                     ((L.Position.x < pL.Position.x && pL.Position.x <= R.Position.x)
                      || (L.Position.x <= pR.Position.x && pR.Position.x < R.Position.x));
        }

        /// <summary>
        /// Link this platform to an overlaping platform above it. 
        /// </summary>
        /// <param name="P2"></param>
        public void linkOverlapAbove(Platform2D P2)
        {
            NavNode2D p2L = P2.LeftEnd();
            NavNode2D p2R = P2.RightEnd();
            if (LeftEnd().Position.x < p2L.Position.x)
            {
                // case: the left-end of P2 is above this platform
                //
                //        *==========
                //
                //   *============
                //
                foreach (var nd in Nodes)
                {
                    if (nd.Position.x >= p2L.Position.x) break;
                    if (JumpCalc.CanBeJumped(nd, p2L))
                    {
                        nd.LinkJump(p2L);
                    }
                }
            }

            if (RightEnd().Position.x > p2R.Position.x)
            {
                // acse: the right end of P is above this playform
                //      =====*
                //
                //      ==========*
                foreach (var nd in Nodes)
                {
                    if (nd.Position.x <= p2R.Position.x) continue ;
                    if (JumpCalc.CanBeJumped(nd,p2R))
                    {
                        nd.LinkJump(p2R);
                    }
                }
            }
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
                if (nd.Jumps != null)
                {
                    foreach (var n2 in nd.Jumps)
                    {
                        if (n2.Position.y < nd.Position.y)
                        {
                            Debug.DrawLine(new Vector3(nd.Position.x, nd.Position.y - 0.15f, 0), 
                                new Vector3(n2.Position.x, n2.Position.y - 0.15f, 0), 
                                Color.blue, float.PositiveInfinity);
                        }
                        else if (n2.Position.y > nd.Position.y)
                        {
                            Debug.DrawLine(new Vector3(nd.Position.x, nd.Position.y + 0.15f, 0), 
                                new Vector3(n2.Position.x, n2.Position.y + 0.15f, 0), 
                                Color.red, float.PositiveInfinity);
                        }
                        else
                        {
                            Debug.DrawLine(nd.Position, n2.Position, Color.yellow, float.PositiveInfinity);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Contains function to calculate if we can jump between two points. This is done
    /// through an approximation of the actual game physics.
    ///
    /// <para>
    /// For now, only jump for Knight is calculated. Jump height for the Knight
    /// is 2.53. Jump distance (landing in same elevation) is 4.25
    /// </para>
    /// </summary>
    public class JumpCalc
    {
        /// <summary>
        /// A function that approximate the jump trajectory, given in as a function y = f(x).
        /// Knight is assumed.
        /// The jump starts at (0,0), jumping to the right. Max. jump height is assumed to be
        /// 2.53, and jump distance is 4.25 (the curve intersects with (4.25,0).
        /// </summary>
        public static float ApproximatedJumpTrajectory(float x)
        {
            // jump height and distance (for KNIGHT)
            float jumpHeight = 2.53f;
            //float halfJumpDistance = 2.125f;
            float halfJumpDistance = 2.5f;
            return (2 * jumpHeight / halfJumpDistance) * x 
                   - (jumpHeight / (halfJumpDistance * halfJumpDistance))*x*x ;
            
        }

        /// <summary>
        /// Calculate if we can jump from (x0,y0) to (x1,y1) using the jump formula given by
        /// the function approximatedJumpTrajectory.
        /// </summary>
        public static bool CanBeJumped(float x0, float y0, float x1, float y1)
        {
            // apply offset/translation so that we calculate the jump from (0,0), jumping to the right
            x1 = Math.Abs(x0 - x1);
            y1 = y1 - y0;
            // now calculated if we can jump to y1. Give some save epsilon too
            float epsilon = 0.15f;
            float delta = ApproximatedJumpTrajectory(x1) - y1 ;
            //Debug.Log(">>> x1=" + x1 + ", y1=" + y1 + ", delta=" + delta);
            return delta >= epsilon ;
        }

        public static bool CanBeJumped(NavNode2D n1, NavNode2D n2)
        {
            return CanBeJumped(n1.Position.x, n1.Position.y, n2.Position.x, n2.Position.y);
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
        
        Dictionary<NavNode2D, Platform2D> _platformMap = new();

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

        public void AddNodeToPlatform(NavNode2D node, Platform2D platform)
        {   platform.Nodes.Add(node);
            _platformMap.Add(node, platform);
        }

        public Platform2D GetPlatform(NavNode2D node)
        {
            return _platformMap[node];
        }
        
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

        
        public List<NavNode2D> CalculatePath(Vector3 p, Vector3 q, float epsilon)
        {
            NavNode2D src = GetNearNode(p.x, p.y, p.z, epsilon);
            if (src == null) return null;
            NavNode2D dst = GetNearNode(q.x, q.y, q.z, epsilon);
            if (dst == null) return null;
            return ((NavGraph<NavNode2D>) this). CalculatePath(src,dst);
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
                        //Debug.Log(">> occupied tile: " + cell_);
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
                            leftNeighbour.LinkRight(nd);
                        }
                        navgraph.AddNodeToPlatform(nd,currentPlatform);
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
            
            // link the jumps across platforms
            int K = navgraph.Platforms.Count;
            for (int i = 0; i < K; i++)
            {
                Platform2D P1 = navgraph.Platforms[i];
                for (int k = i + 1; k < K; k++)
                {
                    Platform2D P2 = navgraph.Platforms[k];
                    // by the way the platforms are ordered either:
                    //   (1) P2 is at the same elevation with P1, but position on the righ
                    //   (2) of P2 is above P1 (could be left, right of P1, or overlaps above P1)

                    if (P1.LeftEnd().Position.x > P2.RightEnd().Position.x)
                    {   // P2 is on the left of P1
                        P1.LinkLeft(P2);
                    }
                    if (P1.RightEnd().Position.x < P2.LeftEnd().Position.x)
                    {   // P1 is on the left of P2
                        P2.LinkLeft(P1);
                    }
                    if (P1.OverlapedBy(P2)) 
                        P1.linkOverlapAbove(P2);
                }
            }
            
            return navgraph;
        }
    }
    
}