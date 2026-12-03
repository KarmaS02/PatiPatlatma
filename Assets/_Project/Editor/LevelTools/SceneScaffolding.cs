using PatiPatlatma.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PatiPatlatma.Editor.LevelTools
{
    /// <summary>Sahnelerin ortak görsel iskeleti: pixel-perfect kamera ve global 2D ışık.</summary>
    public static class SceneScaffolding
    {
        /// <summary>Kedi evi duvar kâğıdı rengi (referans: #f4e7cf).</summary>
        public static readonly Color32 BackgroundColor = new(0xf4, 0xe7, 0xcf, 0xff);

        public static Camera CreatePixelPerfectCamera(Vector3 lookAt)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(lookAt.x, lookAt.y, -10f);

            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = GameConstants.ReferenceResolution.y / (float)GameConstants.PixelsPerUnit / 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BackgroundColor;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.allowDynamicResolution = false;

            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;

            var ppc = go.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = GameConstants.PixelsPerUnit;
            ppc.refResolutionX = GameConstants.ReferenceResolution.x;
            ppc.refResolutionY = GameConstants.ReferenceResolution.y;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;

            go.AddComponent<AudioListener>();
            return cam;
        }

        public static Light2D CreateGlobalLight()
        {
            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
            light.color = new Color32(0xFF, 0xF6, 0xEA, 0xFF);
            return light;
        }
    }
}
