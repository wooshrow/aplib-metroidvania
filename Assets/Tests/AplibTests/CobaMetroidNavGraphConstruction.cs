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
    /// <summary>
    /// A Coba class to manually check the NavGraph construction, incl the jump-links. You have to
    /// check it manually/visually by looking at drawn DebugLines in the Scene-view. The test is made
    /// to wait for 200sec. WHile it waits, switch from the Play-screen to scene-view screen.
    /// </summary>
    public class CobaMetroidNavGraphConstruction
    {
        
        //[SetUp]
        // public void SetUp()
        // USE Unity Setup due to loadscene is async!
        [UnitySetUp]
        public IEnumerator SetUp() // notice that setup is now a bloody enumerator
        {
            Debug.Log("Starting test...");
            //SceneManager.LoadScene("SimpleTestScene");
            //SceneManager.LoadScene("WallJumpLeft");
            //SceneManager.LoadScene("Ian10M");
            // SceneManager.LoadScene("Ian24--stripped");
            // Async load! Wait till the scene is loaded!
            //yield return SceneManager.LoadSceneAsync("SimpleTestScene");
            yield return SceneManager.LoadSceneAsync("Ian24_stripped");
        }

        [UnityTest]
        public IEnumerator Test0()
        {
            yield return null ; // wait one frame ... for the load scene...
            GameObject ground = GameObject.Find("Ground");
            Debug.Log(">>> constructing the nav graph");
            MetroidNavGraph navgraph = MetroidNavGraph.ConstructMetroidNavGraph(ground);
            navgraph.DebugDraw();
            yield return new WaitForSeconds(200.0f);
        }

    }
}