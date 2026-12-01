using System.Collections;
using NUnit.Framework;
using PatiPatlatma.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PatiPatlatma.Tests.PlayMode
{
    public class BootSceneTests
    {
        [UnityTest]
        public IEnumerator BootScene_Loads_WithPixelPerfectCamera()
        {
            yield return SceneManager.LoadSceneAsync(GameConstants.BootSceneName, LoadSceneMode.Single);
            yield return null;

            Assert.IsTrue(GameBootstrap.HasBooted, "GameBootstrap Awake çalışmadı.");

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
