// FrameGrabber.cs
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

public class FrameCapture : MonoBehaviour
{
    [Header("Capture Settings")]
    public bool startAutomatically = true;
    public KeyCode toggleCaptureKey = KeyCode.P;

    [Header("Offline Frame Control")]
    public bool fixedFrameRate = true;
    public int simulatedFPS = 30;

    [Header("Output Settings")]
    public string saveFolder = "Captures";
    public string filenamePrefix = "img_";
    public bool saveAsEXR = false;
    public int pngScale = 1;

    [Header("Camera Settings")]
    public Camera targetCamera;
    public int renderWidth = 1920;
    public int renderHeight = 1080;

    private bool isCapturing;
    private int currentFrame;
    private string fullPath;

    private RenderTexture renderTex;
    private Texture2D readbackTex;

    void Start()
    {
        if (targetCamera == null) targetCamera = Camera.main;

        fullPath = Path.Combine(Application.persistentDataPath, saveFolder);
        Directory.CreateDirectory(fullPath);

        if (startAutomatically) BeginCapture();
    }

    void OnDestroy()
    {
        ReleaseEXRResources();
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleCaptureKey))
        {
            if (isCapturing) StopCapture();
            else BeginCapture();
        }
    }

    void OnEnable()
    {
        Application.quitting += ReleaseEXRResources;
    }

    void OnDisable()
    {
        Application.quitting -= ReleaseEXRResources;
    }

    void BeginCapture()
    {
        if (isCapturing) return;

        if (fixedFrameRate)
            Time.captureFramerate = simulatedFPS;

        if (saveAsEXR)
        {
            if (targetCamera == null)
            {
                Debug.LogError("FrameGrabber: No camera assigned for EXR capture.");
                return;
            }
            SetupEXRResources();
        }

        isCapturing = true;
        currentFrame = 0;
        StartCoroutine(CaptureFrames());
        Debug.Log($"FrameGrabber: Saving frames to {fullPath} (EXR={saveAsEXR})");
    }

    void StopCapture()
    {
        if (!isCapturing) return;

        isCapturing = false;
        Time.captureFramerate = 0;
        ReleaseEXRResources();
        Debug.Log("FrameGrabber: Capture stopped.");
    }

    System.Collections.IEnumerator CaptureFrames()
    {
        while (isCapturing)
        {
            yield return new WaitForEndOfFrame();

            if (saveAsEXR) SaveEXRFrame();
            else
            {
                string path = Path.Combine(fullPath, $"{filenamePrefix}{currentFrame:D6}.png");
                ScreenCapture.CaptureScreenshot(path, pngScale);
            }

            currentFrame++;
        }
    }

    void SetupEXRResources()
    {
        renderTex = new RenderTexture(renderWidth, renderHeight, 24, RenderTextureFormat.ARGBHalf);
        renderTex.Create();

        readbackTex = new Texture2D(renderWidth, renderHeight, TextureFormat.RGBAHalf, false, true);
        targetCamera.targetTexture = renderTex;
    }

    void ReleaseEXRResources()
    {
        if (targetCamera != null) targetCamera.targetTexture = null;
        if (renderTex != null) { renderTex.Release(); Destroy(renderTex); renderTex = null; }
        if (readbackTex != null) { Destroy(readbackTex); readbackTex = null; }
    }

    void SaveEXRFrame()
    {
        targetCamera.Render();

        var previous = RenderTexture.active;
        RenderTexture.active = renderTex;
        readbackTex.ReadPixels(new Rect(0, 0, renderTex.width, renderTex.height), 0, 0, false);
        readbackTex.Apply(false, false);
        RenderTexture.active = previous;

        byte[] exrBytes = readbackTex.EncodeToEXR(Texture2D.EXRFlags.OutputAsFloat);
        string path = Path.Combine(fullPath, $"{filenamePrefix}{currentFrame:D6}.exr");
        File.WriteAllBytes(path, exrBytes);
    }

    public void QuitApplication()
    {
        Application.Quit();
    }
}
