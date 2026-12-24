using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Prehistoric.EditorTools
{
    // Quick look without a build: pictures from fixed places into local/shots. -executeMethod Prehistoric.EditorTools.Shots.Run (needs -Graphics)
    public static class Shots
    {
        static readonly (string n, float h, Vector3 p, Vector3 look)[] S =
        {
            ("1_den", 7.4f, new Vector3(-2.2f, 119.4f, -4.6f), new Vector3(.6f, 120.6f, 10)), ("2_doorway", 7.4f, new Vector3(.3f, 119.9f, 7.5f), new Vector3(3, 119, 40)), ("3_limb", 7.8f, new Vector3(1.2f, 120.2f, 21), new Vector3(3, 119.2f, 50)),
            ("4_back", 9f, new Vector3(4, 121.2f, 40), new Vector3(0, 120, 9)), ("5_down", 8.5f, new Vector3(5.5f, 120.4f, 36), new Vector3(24, 0, 110)), ("6_ground", 8.5f, new Vector3(18, 2.6f, 62), new Vector3(60, 8, 24)), ("7_trunk", 10f, new Vector3(-40, 60, 95), new Vector3(0, 90, 0)), ("8_dusk", 19f, new Vector3(1.2f, 120.2f, 21), new Vector3(3, 121, 60)),
        };
        public static void Run()
        {
            EditorSceneManager.OpenScene(ProjectSetup.Scene); Directory.CreateDirectory("local/shots"); var c = Camera.main; var d = Object.FindAnyObjectByType<Daylight>(); var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); c.targetTexture = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            foreach (var s in S)
            {
                d.hour = s.h; d.Apply(); c.transform.position = s.p; c.transform.LookAt(s.look); for (int i = 0; i < 10; i++) c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply(); File.WriteAllBytes($"local/shots/{s.n}.jpg", t.EncodeToJPG(88));
            }
            Debug.Log("[Shots] done"); 
        }
    }
}
