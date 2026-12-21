using Aplib.Core;
using Aplib.Core.Belief.Beliefs;
using Aplib.Core.Belief.BeliefSets;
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
    /// A test showing the use of tactic and goal (aplib) to do a programatic
    /// play test.
    /// </summary>
    public class MovementTest
    {
        [UnityTest]
        public IEnumerator PerformMovementTest()
        {
            // Arrange
            InputGenerator inputGenerator = InputGenerator.instance;
            MetroidtBeliefSet beliefSet = new();

            // Create an intent for the agent that moves the agent towards the target position.
            Action<MetroidtBeliefSet> move = MetroidBDILib.MoveToRedTarget(inputGenerator);
            // and an intent to stop moving
            Action<MetroidtBeliefSet> stopMovement = MetroidBDILib.StopMovement(inputGenerator);
            
            bool hasReachedTarget(MetroidtBeliefSet beliefSet)
            {
                GameObject player = beliefSet.Player;
                Vector2 playerPosition = player.transform.position;
                Vector2 targetPosition = beliefSet.TargetPosition;
                return Vector2.Distance(playerPosition, targetPosition) < 1f;
            }

            FirstOfTactic<MetroidtBeliefSet> moveTactic = new(
                // guarded tactic:
                new PrimitiveTactic<MetroidtBeliefSet>(stopMovement,hasReachedTarget),
                // unguarded tactic:
                new PrimitiveTactic<MetroidtBeliefSet>(move));

            // Create a desire for the agent to reach the target position.
            Goal<MetroidtBeliefSet> reachTargetGoal = new(
                moveTactic,
                beliefSet => hasReachedTarget(beliefSet)
            );
            PrimitiveGoalStructure<MetroidtBeliefSet> reachTargetGoal_ = new(reachTargetGoal);
            DesireSet<MetroidtBeliefSet> desireSet = new(reachTargetGoal_);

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
            Debug.Log("Starting test MovementTest");
            SceneManager.LoadScene("SimpleTestScene");
        }
    }
}
