using System.Collections;
using NUnit.Framework;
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
        public IEnumerator BootScene_Boots_ThenMenuHasPixelPerfectCamera()
        {
            yield return SceneManager.LoadSceneAsync(GameConstants.BootSceneName, LoadSceneMode.Single);
            Assert.IsTrue(GameBootstrap.HasBooted, "GameBootstrap Awake çalışmadı.");
            Assert.IsNotNull(GameManager.Instance, "Boot kalıcı GameManager'ı oluşturmalı.");

            for (int i = 0; i < 10 && SceneManager.GetActiveScene().name != "MainMenu"; i++) yield return null;
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);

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
