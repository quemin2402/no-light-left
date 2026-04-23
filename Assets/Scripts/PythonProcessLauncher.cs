using UnityEngine;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

public class PythonProcessLauncher : MonoBehaviour
{
    [Header("Python Launch")]
    public bool autoStartPython = true;
    public string pythonExePath = "python";
    public string scriptPath = "";
    public bool hideWindow = false;

    private Process pythonProcess;

    private void Start()
    {
        bool allowCamera = GameSettings.Instance != null && GameSettings.Instance.allowCameraEmotionTracking;

        if (!allowCamera)
        {
            Debug.Log("[PythonProcessLauncher] Camera tracking disabled by user.");
            return;
        }

        if (!autoStartPython)
            return;

        StartPython();
    }

    public void StartPython()
    {
        if (string.IsNullOrWhiteSpace(scriptPath))
        {
            Debug.LogError("[PythonProcessLauncher] scriptPath is empty.");
            return;
        }

        try
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = pythonExePath,
                Arguments = $"\"{scriptPath}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = hideWindow
            };

            pythonProcess = new Process();
            pythonProcess.StartInfo = startInfo;

            pythonProcess.OutputDataReceived += (sender, args) =>
            {
                if (!string.IsNullOrEmpty(args.Data))
                    Debug.Log("[PYTHON] " + args.Data);
            };

            pythonProcess.ErrorDataReceived += (sender, args) =>
            {
                if (!string.IsNullOrEmpty(args.Data))
                    Debug.LogWarning("[PYTHON ERR] " + args.Data);
            };

            pythonProcess.Start();
            pythonProcess.BeginOutputReadLine();
            pythonProcess.BeginErrorReadLine();

            Debug.Log("[PythonProcessLauncher] Python process started.");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[PythonProcessLauncher] Failed to start Python: " + e.Message);
        }
    }

    private void OnApplicationQuit()
    {
        StopPython();
    }

    public void StopPython()
    {
        try
        {
            if (pythonProcess != null && !pythonProcess.HasExited)
            {
                pythonProcess.Kill();
                pythonProcess.Dispose();
                Debug.Log("[PythonProcessLauncher] Python process stopped.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[PythonProcessLauncher] Failed to stop Python: " + e.Message);
        }
    }
}