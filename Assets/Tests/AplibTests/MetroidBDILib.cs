using Aplib.Core;
using Aplib.Core.Belief.Beliefs;
using Aplib.Core.Belief.BeliefSets;
using Aplib.Core.Desire.Goals;
using Aplib.Core.Intent.Actions;
using Aplib.Core.Intent.Tactics;
using UnityEngine;

namespace Tests.AplibTests
{
    public class MetroidtBeliefSet : BeliefSet
    {
        /// <summary>
        /// The player object in the scene.
        /// </summary>
        public readonly Belief<GameObject, GameObject> Player =
            new(reference: GameObject.Find("Player"), x => x);

        /// <summary>
        /// The target position that the player needs to move towards.
        /// </summary>
        public readonly Belief<Transform, Vector2> TargetPosition =
            new(GameObject.Find("Target").transform, x => x.position);
    }

    public class MetroidBDILib
    {
        // Return/construct an action for the agent that moves the agent towards a certain target-object
        // in the scene. The position of this target is copied to the belief.
        public static Action<MetroidtBeliefSet> MoveToRedTarget(InputGenerator inputGenerator)
        {
            return new Action<MetroidtBeliefSet> (
                    beliefSet =>
                    {
                        GameObject player = beliefSet.Player;
                        Vector2 playerPosition = player.transform.position;
                        Vector2 targetPosition = beliefSet.TargetPosition;
                        Vector2 direction = (targetPosition - playerPosition).normalized;
                        inputGenerator.MoveTowards(direction);
                    });
        }

        public static Action<MetroidtBeliefSet> StopMovement(InputGenerator inputGenerator)
        {
            return new Action<MetroidtBeliefSet>(beliefSet =>
            {
                inputGenerator.ReleaseMovement();
                inputGenerator.ReleaseJump();
            });
        }

    }
}