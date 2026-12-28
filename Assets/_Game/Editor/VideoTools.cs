using System;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Media;
using UnityEngine;

// Gameplay video: a separate capture build, and H.264 encoding of the captured frames. See Scripts/Core/VideoCapture.cs.
public static class VideoTools
{
    // Batch: -executeMethod VideoTools.Build. The define exists only for this build; Project Settings stay as they are.
    public static void Build()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "Builds/WhisperOfErevale-video/WhisperOfErevale.exe",
            target = BuildTarget.StandaloneWindows64,
            extraScriptingDefines = new[] { "EREVALE_VIDEO" }
        });
        Debug.Log($"Portfolio build: {report.summary.result}, {report.summary.totalErrors} errors");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    // Batch: -executeMethod VideoTools.Encode -videoJobs "<list.txt>|<audio.f32>|<out.mp4>|<Mbit/s>[|fps]", one per line. One image path per output frame; stereo 48 kHz floats.
    public static void Encode()
    {
        string[] args = Environment.GetCommandLineArgs();
        foreach (string job in File.ReadAllLines(args[Array.IndexOf(args, "-videoJobs") + 1])) if (job.Trim() != "") EncodeOne(job.Split('|'));
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
    private static void EncodeOne(string[] job)
    {
        const int width = 1920, height = 1080, rate = 48000; int fps = job.Length > 4 ? int.Parse(job[4]) : 60, perFrame = rate / fps * 2;
        string[] frames = File.ReadAllLines(job[0]);
        var sound = new float[(new FileInfo(job[1]).Length) / 4];
        Buffer.BlockCopy(File.ReadAllBytes(job[1]), 0, sound, 0, sound.Length * 4);
        var video = new VideoTrackEncoderAttributes(new H264EncoderAttributes { gopSize = 60, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High })
        { frameRate = new MediaRational(fps), width = width, height = height, targetBitRate = uint.Parse(job[3]) * 1000000u, bitRateMode = VideoBitrateMode.High, includeAlpha = false };
        var audio = new AudioTrackAttributes { sampleRate = new MediaRational(rate), channelCount = 2, language = "vi" };
        var source = new Texture2D(2, 2); var picture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        string last = null;
        using (var encoder = new MediaEncoder(job[2], video, audio))
        using (var buffer = new NativeArray<float>(perFrame, Allocator.Persistent))
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] != last) { source.LoadImage(File.ReadAllBytes(frames[i])); picture.SetPixels32(source.GetPixels32()); last = frames[i]; }
                encoder.AddFrame(picture);
                var part = new float[perFrame]; Array.Copy(sound, Math.Min(sound.Length, i * perFrame), part, 0, Math.Max(0, Math.Min(perFrame, sound.Length - i * perFrame)));
                buffer.CopyFrom(part); encoder.AddSamples(buffer);
            }
        Debug.Log($"VIDEO_DONE {job[2]} {frames.Length} frames {new FileInfo(job[2]).Length / 1048576} MB");
    }
}
