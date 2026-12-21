using Aplib.Core;
using Aplib.Core.Desire.Goals;
using Aplib.Core.Intent.Actions;
using Aplib.Core.Intent.Tactics;
using NUnit.Framework;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Aplib.Core.Desire.GoalStructures;
using Aplib.Core.Desire.DesireSets;
using Aplib.Core.Agents;
using Aplib.Integrations.Unity;

namespace Tests.AplibTests
{
    /// <summary>
    /// Just a simple test to verify that the agent and aplib runner are working.
    /// </summary>
    public class TestingTest
    {
        /// <summary>
        /// A UnityTest behaves like a coroutine in Play Mode. In Edit Mode you can use `yield return null;` to skip a frame.
        /// </summary>
        [UnityTest]
        public IEnumerator PerformTestingTest()
        {
            // Arrange
            // Create a belief set for the agent.
            MetroidtBeliefSet beliefSet = new();

            // Create an intent for the agent that moves the agent towards the target position.
            Action<MetroidtBeliefSet> moveTowardsTargetAction = new(
                beliefSet =>
                {
                    GameObject player = beliefSet.Player;
                    const float playerSpeed = 5f;
                    Vector2 playerPosition = player.transform.position;
                    Vector2 targetPosition = beliefSet.TargetPosition;
                    player.transform.position = Vector2.MoveTowards(playerPosition,
                        targetPosition,
                        maxDistanceDelta: playerSpeed * Time.deltaTime
                    );
                }
            );
            PrimitiveTactic<MetroidtBeliefSet> moveTowardsTargetTactic = new(moveTowardsTargetAction);

            // Create a desire for the agent to reach the target position.
            Goal<MetroidtBeliefSet> reachTargetGoal = new(
                moveTowardsTargetTactic,
                beliefSet =>
                {
                    GameObject player = beliefSet.Player;
                    Vector2 playerPosition = player.transform.position;
                    Vector2 targetPosition = beliefSet.TargetPosition;
                    return Vector2.Distance(playerPosition, targetPosition) < 0.1f;
                }
            );
            PrimitiveGoalStructure<MetroidtBeliefSet> reachTargetGoalStructure = new(reachTargetGoal);
            RepeatGoalStructure<MetroidtBeliefSet> repeat = new(reachTargetGoalStructure);
            DesireSet<MetroidtBeliefSet> desireSet = new(repeat);

            // Setup the agent with the belief set and desire set and initialize the test runner.
            BdiAgent<MetroidtBeliefSet> agent = new(beliefSet, desireSet);
            AplibRunner testRunner = new(agent);

            // Act
            yield return testRunner.Test();

            // Assert
            Assert.AreEqual(CompletionStatus.Success, agent.Status);


        }

        [SetUp]
        public void SetUp()
        {
            Debug.Log("Starting test TestingTest");
            SceneManager.LoadScene("SimpleTestScene");
        }

        [TearDown]
        public void TearDown()
        {
            Debug.Log("Finished test TestingTest");
        }
    }
}
