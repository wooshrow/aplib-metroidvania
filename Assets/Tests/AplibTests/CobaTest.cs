using System.Collections;
using System.Collections.Generic;
using Aplib.Core.Agents;
using Aplib.Core.Desire.DesireSets;
using Aplib.Core.Desire.Goals;
using Aplib.Core.Desire.GoalStructures;
using Aplib.Core.Intent.Actions;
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
        public static PrimitiveTactic<MetroidtBeliefSet> NavigateTo(InputGenerator inputGenerator,
            Vector3 destination,
            MetroidNavGraph navGraph,
            float epsilon
            )
        {

            List<NavNode2D> path = null;
            bool impossible = false;
            int k = 0;
            
            Action<MetroidtBeliefSet> alpha = new (beliefSet =>
            {
                GameObject player = beliefSet.Player;
                Collider2D playerCollider = player.GetComponent<Collider2D>();
                Bounds bounds = playerCollider.bounds;
                //Vector3 p = player.transform.position;
                // feet position
                Vector3 p = new(bounds.center.x, bounds.min.y, 0);
                k++;
                if (path == null)
                {
                    path = navGraph.CalculatePath(p, destination, epsilon);
                    if (path == null)
                    {   // there is no path to the destination
                        Debug.Log(">>> No path found, k=" + k);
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

        [SetUp]
        public void SetUp()
        {
            Debug.Log("Starting test MovementTest");
            SceneManager.LoadScene("SimpleTestScene");
        }

        [UnityTest]
        public IEnumerator Test0()
        {
            GameObject ground = GameObject.Find("Ground");
            MetroidNavGraph navgraph = MetroidNavGraph.ConstructMetroidNavGraph(ground);
            navgraph.DebugDraw();
            
            // Arrange
            InputGenerator inputGenerator = InputGenerator.instance;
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
            PrimitiveTactic<MetroidtBeliefSet> baseNavigateTac = NavigateTo(inputGenerator, destination, navgraph, 0.8f);
            // and one to stop moving
            PrimitiveTactic<MetroidtBeliefSet> stopMoveTac = new(MetroidBDILib.StopMovement(inputGenerator), hasReachedTarget);
                
            FirstOfTactic<MetroidtBeliefSet> navigateTac = new(
                stopMoveTac, 
                baseNavigateTac);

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
            
            
            //yield return new WaitForSeconds(20.0f);
            
        }
    }
}