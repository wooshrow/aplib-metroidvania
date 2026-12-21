using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

namespace Tests.AplibTests
{
    public class CobaTest
    {
        
        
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
            
            yield return new WaitForSeconds(20.0f);
            
        }
    }
}