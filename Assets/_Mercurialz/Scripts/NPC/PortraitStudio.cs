using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Mercurialz
{
    /// <summary>Renders one small portrait per candidate for the phone, using copies far below the map.</summary>
    public sealed class PortraitStudio : MonoBehaviour
    {
        public void Capture(List<Candidate> list) => StartCoroutine(Run(list));

        IEnumerator Run(List<Candidate> list)
        {
            var cams = new List<Camera>();
            // Destroying a camera also clears its target texture, so cameras share a temporary one and portraits are copies.
            var shared = RenderTexture.GetTemporary(384, 384, 24, RenderTextureFormat.ARGB32);
            var root = new GameObject("PortraitStudio").transform;
            root.position = new Vector3(0, -60, 0);
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                var at = root.position + Vector3.right * (i * 8);
                var go = new GameObject("Portrait");
                go.transform.SetParent(root);
                go.transform.position = at;
                go.transform.rotation = Quaternion.Euler(0, 200, 0);
                var v = go.AddComponent<CharacterVisual>();
                v.Material = GameManager.Instance.Content.toonMaterial;
                v.Apply(c.npc.Visual.Look);
                v.SetShadows(false);
                c.portrait = new RenderTexture(384, 384, 0, RenderTextureFormat.ARGB32) { name = "Portrait" + i };
                c.portrait.Create();
                var cam = new GameObject("Cam").AddComponent<Camera>();
                cam.transform.SetParent(root);
                cam.transform.position = at + new Vector3(0, 1.1f, -5);
                cam.orthographic = true;
                cam.orthographicSize = 1.12f;
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 9;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(0xCF, 0xE6, 0xF7, 255);
                cam.targetTexture = shared;
                cam.enabled = false;
                cams.Add(cam);
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderShadows = false;
                data.renderPostProcessing = false;
            }
            // Drawn on request, one per frame, so loading does not hitch and nothing depends on camera order.
            yield return null;
            for (int i = 0; i < cams.Count; i++)
            {
                var cam = cams[i];
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = shared };
                if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
                else cam.Render();
                Graphics.Blit(shared, list[i].portrait);
                cam.targetTexture = null;
                yield return null;
            }
            RenderTexture.ReleaseTemporary(shared);
            Destroy(root.gameObject);
        }
    }
}
