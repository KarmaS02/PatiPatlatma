using System.Collections;
using NUnit.Framework;
using PatiPatlatma.Arena;
using PatiPatlatma.Core;
using PatiPatlatma.GameFlow;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PatiPatlatma.Tests.PlayMode
{
    public class BootSceneTests
    {
        [TearDown]
        public void TearDown()
        {
            if (GameManager.Instance != null) Object.DestroyImmediate(GameManager.Instance.gameObject);
        }

        [UnityTest]
        public IEnumerator BootScene_Boots_ThenArenaHasPixelPerfectCamera()
        {
            yield return SceneManager.LoadSceneAsync(GameConstants.BootSceneName, LoadSceneMode.Single);
            Assert.IsTrue(GameBootstrap.HasBooted, "GameBootstrap Awake çalışmadı.");

            // Ana akış Pati Arena: Boot → Arena sahnesi (kedi evi menüsü).
            for (int i = 0; i < 10 && SceneManager.GetActiveScene().name != StoryBridge.ArenaScene; i++) yield return null;
            Assert.AreEqual(StoryBridge.ArenaScene, SceneManager.GetActiveScene().name);
            yield return null;
            var app = Object.FindAnyObjectByType<ArenaApp>();
            Assert.IsNotNull(app, "Arena sahnesinde ArenaApp yok.");
            Assert.AreEqual(PatiPatlatma.Arena.UI.ScreenId.Menu, app.UI.Current);

            var cam = Camera.main;
            Assert.IsNotNull(cam, "MainCamera yok.");
            Assert.IsTrue(cam.orthographic);

            var ppc = cam.GetComponent<PixelPerfectCamera>();
            Assert.IsNotNull(ppc, "PixelPerfectCamera yok.");
            Assert.AreEqual(GameConstants.PixelsPerUnit, ppc.assetsPPU);
            Assert.AreEqual(GameConstants.ReferenceResolution.x, ppc.refResolutionX);
            Assert.AreEqual(GameConstants.ReferenceResolution.y, ppc.refResolutionY);
        }
    }
}
