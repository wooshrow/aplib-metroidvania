using System;
using System.Collections;
using System.Collections.Generic;
using Aplib.Core.Agents;
using Aplib.Core.Desire.DesireSets;
using Aplib.Core.Desire.Goals;
using Aplib.Core.Desire.GoalStructures;
using Aplib.Core.Intent.Tactics;
using Aplib.Integrations.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

namespace Tests.AplibTests
{
    public class CobaTest
    {
        
        /// <summary>
        /// Return a primitive tactic to calculate and follow a path to the destination, assuming the
        /// destination is on the same platform. That is, the tactic does not incorporate jumping.
        /// </summary>
        public static PrimitiveTactic<MetroidtBeliefSet> NavigateToOnFlat(InputGenerator inputGenerator,
            Vector3 destination,
            MetroidNavGraph navGraph,
            float epsilon
            )
        {

            List<NavNode2D> path = null;
            bool impossible = false;
            //int k = 0;

            Aplib.Core.Intent.Actions.Action<MetroidtBeliefSet> alpha = new (beliefSet =>
            {
                GameObject player = beliefSet.Player;
                Collider2D playerCollider = player.GetComponent<Collider2D>();
                Bounds bounds = playerCollider.bounds;
                // the player's feet position
                Vector3 p = new(bounds.center.x, bounds.min.y, 0);
                //k++;
                if (path == null)
                {
                    path = navGraph.CalculatePath(p, destination, epsilon);
                    if (path == null)
                    {   // there is no path to the destination
                        //Debug.Log(">>> No path found, k=" + k);
                        impossible = true;
                        return;
                    }
                }

                if (path.Count == 0)
                {
                    // the last node in the path was already visited
                    return;
                }

                NavNode2D nd = null;
                for (int i = 0; i < path.Count; i++)
                { 
                    nd = path[0];
                    if (nd.DistSq(p) < epsilon)
                        path.RemoveAt(0);
                    else break;
                }

                Vector2 p_ = p;
                Vector2 q_ = destination;
                Vector2 direction = (q_ - p_).normalized;
                inputGenerator.MoveTowards(direction);
            });
            
            // a tatic that navigates along the path to the destination. Is no longer enabled
            // once navigation is judged as impossible
            PrimitiveTactic<MetroidtBeliefSet> tactic = new(alpha, beliefSet => ! impossible);
            
            return tactic;
        }
        
        /// <summary>
        /// Just a simplistic jump tactic. This is just for trying out a jump.
        /// </summary>
        public static PrimitiveTactic<MetroidtBeliefSet> Jump(InputGenerator inputGenerator,
            Vector3 destination,
            float epsilon
        )
        {
            bool aboveTarget = false;
            bool jumpStarted = false;

            Aplib.Core.Intent.Actions.Action<MetroidtBeliefSet> alpha = new(beliefSet =>
            {
                if (aboveTarget)
                {
                    // if already above the target, do nothing
                    return;
                }

                GameObject player = beliefSet.Player;
                Collider2D playerCollider = player.GetComponent<Collider2D>();
                Bounds bounds = playerCollider.bounds;
                // the player's feet position
                Vector3 p = new(bounds.center.x, bounds.min.y, 0);
                //Debug.Log("=== " + p);
                float d = p.x - destination.x;
                float dsq = d * d;
                if (dsq < epsilon)
                {
                    Debug.Log(">>> above target");
                    aboveTarget = true;
                    inputGenerator.ReleaseMovement();
                    inputGenerator.ReleaseJump();
                    return;
                }

                Vector2 p_ = p;
                Vector2 q_ = destination;
                Vector2 direction = (q_ - p_).normalized;
                inputGenerator.MoveTowards(direction);
                inputGenerator.HoldJump();
            });
                
            PrimitiveTactic<MetroidtBeliefSet> tactic = new(alpha);
            return tactic ;
        }

        public static (PrimitiveTactic<MetroidtBeliefSet>, PrimitiveTactic<MetroidtBeliefSet>) 
            NavigateTo(InputGenerator inputGenerator,
            Vector3 destination,
            MetroidNavGraph navGraph,
            float epsilon
        )
        {
            // tactic-states:
            
            // the path to destinatin
            List<NavNode2D> path = null;
            Platform2D currentPlatform = null;
            // true if at some point the destinagtion becomes unreachable
            bool impossible = false;
            
            // true when the agent is busy with jumping
            bool jumping = false;
            bool aboveTarget = false;
            
            //int k = 0;

            Vector3 PlayerFeetPosition(MetroidtBeliefSet B)
            {
                GameObject player = B.Player;
                Collider2D playerCollider = player.GetComponent<Collider2D>();
                Bounds bounds = playerCollider.bounds;
                // the player's feet position
                Vector3 p = new(bounds.center.x, bounds.min.y, 0);
                return p;
            }
            
            void RefreshPath(MetroidtBeliefSet B)
            {
                if (path != null) return;
                Vector3 p = PlayerFeetPosition(B);
                path = navGraph.CalculatePath(p, destination, epsilon);
                if (path == null)
                {   // there is no path to the destination
                    //Debug.Log(">>> No path found, k=" + k);
                    impossible = true;
                }
                else
                {
                    currentPlatform = navGraph.GetPlatform(path[0]) ;
                }
            }

            bool HeadNodeOnTheSamePlatform()
            {
                if (path.Count == 0) 
                    return false; // there is no next node
                return navGraph.GetPlatform(path[0]) == currentPlatform;
            }
            
            // Action to move the agent horizontally. following the path, and on a platfarm
            Aplib.Core.Intent.Actions.Action<MetroidtBeliefSet> onPlatformMove = new (beliefSet =>
            {
                Vector3 p = PlayerFeetPosition(beliefSet);
                //k++;
                // at this point path can't be null
                if (path.Count == 0)
                {
                    // the last node in the path was already visited
                    return;
                }

                NavNode2D nd = null;
                for (int i = 0; i < path.Count; i++)
                { 
                    nd = path[0];
                    if (nd.DistSq(p) < epsilon)
                        path.RemoveAt(0);
                    else break;
                }
                Vector2 p_ = p;
                Vector2 q_ = destination;
                Vector2 direction = (q_ - p_).normalized;
                inputGenerator.MoveTowards(direction);
            });
            
            // a tatic that navigates along the path to the destination using on-platform moves.
            // It is only enbled if the head node on the path is at the same elevation
            // once navigation is judged as impossible
            PrimitiveTactic<MetroidtBeliefSet> onPlatformNavigateTac = new(onPlatformMove, 
                beliefSet =>
                {   RefreshPath(beliefSet);
                    return !impossible && HeadNodeOnTheSamePlatform();
                });
            
            // jump-action
            Aplib.Core.Intent.Actions.Action<MetroidtBeliefSet> jump = new(beliefSet =>
            {
                Vector3 p = PlayerFeetPosition(beliefSet);
                NavNode2D nd = path[0] ;
                
                if (aboveTarget)
                {
                    float dy = p.y = nd.Position.y;
                    float dysq = dy * dy;
                    if (dysq < epsilon)
                    {
                        // arrive at the target node, stop jumping:
                        path.RemoveAt(0);
                        currentPlatform = navGraph.GetPlatform(nd);
                        jumping = false;
                    }
                    else
                    {
                        // else just float down. Do nothing
                    }
                    return;
                }

                //Debug.Log("=== " + p);
                float dx = p.x - nd.Position.x;
                float dxsq = dx * dx;
                if (dxsq < epsilon)
                {
                    Debug.Log(">>> above target");
                    aboveTarget = true;
                    inputGenerator.ReleaseMovement();
                    inputGenerator.ReleaseJump();
                    return;
                }
                // 
                Vector2 p_ = p;
                Vector2 q_ = destination;
                Vector2 direction = (q_ - p_).normalized;
                inputGenerator.MoveTowards(direction);
                inputGenerator.HoldJump();
            });
            
            // Jump-tactic. The tactic becomes enabled when the head node in the path
            // is located in a different platform. It remains enabled while it is still
            // "jumping"/airborne. It becomes disabled again when the jumnp target is
            // reached.
            // NOTE: does not account for jump-failure! TODO.
            PrimitiveTactic<MetroidtBeliefSet> JumpTac = new(jump, 
                beliefSet =>
                {
                    if (jumping) return true;
                    
                    RefreshPath(beliefSet);
                    if (impossible || path.Count == 0) return false;
                    if (!HeadNodeOnTheSamePlatform())
                    {
                        jumping = true;
                        return true;
                    }
                    return false;
                } );
            
            return (onPlatformNavigateTac, JumpTac);
        }

        //[SetUp]
        //  public void SetUp()
        // USE Unity Setup due to loadscene is async!
        [UnitySetUp]
        public IEnumerator SetUp() // notice that setup is now a bloody enumerator
        {
            Debug.Log("Starting test...");
            // SceneManager.LoadScene("SimpleTestScene");
            // SceneManager.LoadScene("WallJumpLeft");
            // Async load! Wait till the scene is loaded!
            yield return SceneManager.LoadSceneAsync("SimpleTestScene");
            
            // Reset the input generator here! It has a static state, which is kept by Unity
            // between test-runs (even after this test class closes). This is Unity bad quirk :(
            // Recommendation is to refactor so that we don't rely on static states anymore.
            // But this is something for another time; TODO.
            InputGenerator inputGenerator = InputGenerator.instance;
            inputGenerator.ReleaseMovement();
            inputGenerator.ReleaseJump();
            inputGenerator.ClearInputActions();
        }

        [UnityTest]
        public IEnumerator Test0()
        {
            yield return null ; // wait one frame ... for the load scene...
            GameObject ground = GameObject.Find("Ground");
            MetroidNavGraph navgraph = MetroidNavGraph.ConstructMetroidNavGraph(ground);
            
            // Arrange
            InputGenerator inputGenerator = InputGenerator.instance;
            inputGenerator.EnableDebugPrints();
            
            MetroidtBeliefSet beliefSet = new();

            bool hasReachedTarget(MetroidtBeliefSet beliefSet)
            {
                GameObject player = beliefSet.Player;
                Vector2 playerPosition = player.transform.position;
                Vector2 targetPosition = beliefSet.TargetPosition;
                return Vector2.Distance(playerPosition, targetPosition) < 1f;
            }
            
            // Create an intent for the agent that moves the agent towards the target position.
            Vector2 qq = beliefSet.TargetPosition;
            Vector3 destination = new(qq.x, qq.y, 0);
            PrimitiveTactic<MetroidtBeliefSet> baseNavigateTac = NavigateToOnFlat(inputGenerator, destination, navgraph, 0.8f);
            var (baseNavigateTac2, JumpTac2) = NavigateTo(inputGenerator, destination, navgraph, 0.8f);
            // and one to stop moving
            PrimitiveTactic<MetroidtBeliefSet> stopMoveTac = new(MetroidBDILib.StopMovement(inputGenerator), hasReachedTarget);
            
            FirstOfTactic<MetroidtBeliefSet> navigateTac = new(
                //stopMoveTac, ... don't actually need this
                //baseNavigateTac
                //Jump(inputGenerator,destination,0.1f)
                baseNavigateTac2,
                JumpTac2
                );
            
            
            // Create a desire for the agent to reach the target position.
            Goal<MetroidtBeliefSet> reachTargetGoal = new(
                navigateTac,
                beliefSet => hasReachedTarget(beliefSet)
            );
            PrimitiveGoalStructure<MetroidtBeliefSet> reachTargetGoal_ = new(reachTargetGoal);
            DesireSet<MetroidtBeliefSet> desireSet = new(reachTargetGoal_);

            // Setup the agent with the belief set and desire set and initialize the test runner.
            BdiAgent<MetroidtBeliefSet> agent = new(beliefSet, desireSet);
            AplibRunner testRunner = new(agent);

            // Act
            yield return testRunner.Test();
        }

    }
}